using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Business rules for the Interview Pipeline:
    /// - Shows candidates whose screening is Shortlisted (set on Screening &amp; Calling). A shortlisted
    ///   candidate always has a stage (CK_Applications_StageByScreening); Rejected candidates stay listed as Rejected.
    /// - Recruiters see their own requisitions' candidates; the HR Manager sees all (optionally one recruiter).
    /// - Any stage can be chosen (agreed 9 Dec), for one candidate or many at once ("Apply to selected").
    ///   Every change is logged in StatusHistory. A candidate still "Not called" is marked Connected (as in the prototype).
    /// - Round 1, Round 2 and HR Round have an interview date/time (India time) and feedback, one per round.
    /// </summary>
    public sealed class PipelineService : IPipelineService
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger<PipelineService> _log;
        private readonly IMapper _mapper;

        public PipelineService(IApplicationDbContext context, ILogger<PipelineService> log, IMapper mapper)
        {
            _context = context;
            _log = log;
            _mapper = mapper;
        }

        public async Task<List<PipelineItemDto>> GetPipelineAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var query = PipelineQuery(me);
            if (requisitionId is not null)
            {
                query = query.Where(a => a.RequisitionId == requisitionId);
            }
            if (me.IsHrManager && recruiterUserId is not null)
            {
                query = query.Where(a => a.Requisition.RecruiterUserId == recruiterUserId);
            }

            var applications = await query
                .OrderBy(a => a.Requisition.RequisitionId)
                .ThenBy(a => a.Candidate.FullName)
                .ToListAsync(ct);
            return _mapper.Map<List<PipelineItemDto>>(applications);
        }

        public async Task<List<PipelineStageDto>> GetStagesAsync(CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            // Schedule Interview is retired (23 Dec); the row stays for older history but is no longer offered.
            var stages = await _context.PipelineStages
                .Where(s => s.StageId != PipelineIds.StageScheduleInterview)
                .OrderBy(s => s.SortOrder).ThenBy(s => s.StageId).ToListAsync(ct);
            return _mapper.Map<List<PipelineStageDto>>(stages);
        }

        /// <summary>
        /// Why a forward move to this stage is not allowed yet, or null: a round stage only once that round is booked;
        /// Selected only after the HR Round. Interview Schedule / Client Submitted are chosen by hand from Shortlisted (no date).
        /// Back moves (the HR Manager's corrections) and Rejected are not affected.
        /// </summary>
        private static string? InterviewStageBlock(CandidateApplication application, PipelineStage to)
        {
            if (application.StageId == to.StageId || to.StageId == PipelineIds.StageRejected) return null;
            // Back moves are the HR Manager's corrections; reopening a Rejected candidate is checked like a forward move.
            if (application.PipelineStage is not null && to.SortOrder < application.PipelineStage.SortOrder
                && application.StageId != PipelineIds.StageRejected) return null;
            bool Completed(byte stageId) => application.Interviews.Any(i => i.StageId == stageId && i.Status == InterviewStatuses.Completed);
            // Booking a round moves the candidate to it; by hand only when that round is already booked (corrections).
            if (PipelineIds.RoundLevel(to.StageId) > 0 && !application.Interviews.Any(i => i.StageId == to.StageId))
                return $"{to.Name} is set when that round is booked. Use Schedule {to.Name}.";
            if (to.StageId is PipelineIds.StageSelected or PipelineIds.StageOffered or PipelineIds.StageJoined && !Completed(PipelineIds.StageHrRound))
                return "Selected can be chosen once the HR Round is held and all its feedback is in.";
            return null;
        }

        /// <summary>A step back (Rejected counts as last, so leaving it is one) or a switch to the paired stage.</summary>
        private static bool IsCorrection(CandidateApplication application, PipelineStage to) =>
            application.PipelineStage is not null && application.StageId != to.StageId
            && (to.SortOrder < application.PipelineStage.SortOrder || PipelineIds.Sibling(application.StageId!.Value) == to.StageId);

        /// <summary>True when an interview round comes after the new stage: a later step, or the other round of the same step.</summary>
        private static bool IsAfter(PipelineStage round, PipelineStage to) =>
            round.SortOrder > to.SortOrder || (round.SortOrder == to.SortOrder && round.StageId != to.StageId);

        public async Task<List<PipelineItemDto>> UpdateStageAsync(UpdatePipelineStageRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var ids = request?.ApplicationIds?.Distinct().ToList() ?? [];

            var errors = new ValidationErrors();
            if (ids.Count == 0) errors.Add("applicationIds", "Select at least one candidate.");
            else if (ids.Count > PipelineLimits.MaxBulk) errors.Add("applicationIds", $"Select up to {PipelineLimits.MaxBulk} candidates at a time.");

            PipelineStage? stage = null;
            if (request?.StageId is null) errors.Add("stageId", "Choose the stage.");
            else
            {
                stage = await _context.PipelineStages.FirstOrDefaultAsync(s => s.StageId == request.StageId, ct);
                if (stage is null) errors.Add("stageId", "Choose a valid stage.");
            }
            // Client Submitted needs the client the profile is sent to (agreed 23 Dec).
            var clientName = request?.ClientName?.Trim();
            if (stage?.StageId == PipelineIds.StageClientSubmitted)
            {
                if (string.IsNullOrEmpty(clientName)) errors.Add("clientName", "Enter the client the profile is sent to.");
                else if (clientName.Length > PipelineLimits.ClientNameMax) errors.Add("clientName", $"Keep the client name under {PipelineLimits.ClientNameMax} characters.");
                else if (TextRules.Problem(clientName, TextKind.Text) is { } clientProblem) errors.Add("clientName", clientProblem);
            }
            errors.ThrowIfAny();

            var applications = await _context.CandidateApplications
                .AsTracking()
                .Include(a => a.PipelineStage)
                .Include(a => a.Candidate)
                .Include(a => a.Requisition)
                .Include(a => a.Interviews).ThenInclude(i => i.Scorecards)
                .Where(a => ids.Contains(a.ApplicationId) && a.IsActive && a.ScreeningStatusId == PipelineIds.ScreeningShortlisted
                         && !a.Requisition.IsDeleted
                         && (me.IsHrManager || a.Requisition.RecruiterUserId == me.UserId))
                .ToListAsync(ct);
            if (applications.Count != ids.Count)
            {
                throw new DataNotFoundException("One or more selected candidates were not found in your pipeline. Refresh and try again.");
            }

            // Client Submitted and the client rounds only for client-hire requisitions, for everyone (agreed 23 Dec).
            if (PipelineIds.IsClientStage(stage!.StageId))
            {
                var inHouse = applications.Where(a => a.Requisition.HireType != HireTypes.Client).Select(a => a.Candidate.FullName).ToList();
                if (inHouse.Count > 0)
                {
                    var hireErr = new ValidationErrors();
                    hireErr.Add("stageId", $"{PipelineMessages.ClientHireOnly} Not moved to {stage.Name}: {string.Join(", ", inHouse)}.");
                    hireErr.ThrowIfAny();
                }
            }
            // Rejected by an interview panel: the journey ends, so the only move left is to Rejected (for everyone).
            if (stage!.StageId != PipelineIds.StageRejected)
            {
                var panelRejected = applications
                    .Where(a => a.Interviews.Any(i => i.Status == InterviewStatuses.Completed && PipelineIds.IsRejectedOutcome(i.Outcome)))
                    .Select(a => a.Candidate.FullName)
                    .ToList();
                if (panelRejected.Count > 0)
                {
                    var rejectedErr = new ValidationErrors();
                    rejectedErr.Add("stageId",
                        $"Rejected by an interview panel, so they can only be moved to Rejected. Not moved to {stage.Name}: {string.Join(", ", panelRejected)}.");
                    rejectedErr.ThrowIfAny();
                }
            }
            // One stage at a time, for everyone (the HR Manager included): no skipping stages. Rejected is always allowed.
            var skipped = applications
                .Where(a => PipelineIds.IsForwardSkip(a.StageId, a.PipelineStage?.SortOrder, stage!.StageId, stage.SortOrder))
                .Select(a => $"{a.Candidate.FullName} ({a.PipelineStage?.Name ?? "not in the pipeline"})")
                .ToList();
            if (skipped.Count > 0)
            {
                var skipErr = new ValidationErrors();
                skipErr.Add("stageId", $"Move one stage at a time, or to Rejected. Not moved to {stage!.Name}: {string.Join(", ", skipped)}.");
                skipErr.ThrowIfAny();
            }
            // Interview stages follow real interviews, for everyone (agreed 23 Dec).
            var notReady = applications.Where(a => InterviewStageBlock(a, stage!) is not null).ToList();
            if (notReady.Count > 0)
            {
                var readyErr = new ValidationErrors();
                readyErr.Add("stageId", $"{InterviewStageBlock(notReady[0], stage!)} Not moved: {string.Join(", ", notReady.Select(a => a.Candidate.FullName))}.");
                readyErr.ThrowIfAny();
            }
            // Forward only: a recruiter cannot move a candidate back to an earlier stage (or out of Rejected).
            // The HR Manager can, to correct mistakes. Nothing is changed if any selected candidate would go back.
            if (!me.IsHrManager)
            {
                var backwards = applications
                    .Where(a => a.PipelineStage is not null && stage!.SortOrder < a.PipelineStage.SortOrder)
                    .Select(a => $"{a.Candidate.FullName} ({a.PipelineStage!.Name})")
                    .ToList();
                // Paired stages (Interview Scheduled / Client Submitted, Round 1 / Client Round 1, Round 2 / Client Round 2):
                // once a candidate is at one of them, only the HR Manager can switch to the other.
                var switched = applications
                    .Where(a => a.StageId is byte current && PipelineIds.Sibling(current) == stage!.StageId)
                    .Select(a => $"{a.Candidate.FullName} ({a.PipelineStage!.Name})")
                    .ToList();
                if (switched.Count > 0)
                {
                    var switchErr = new ValidationErrors();
                    switchErr.Add("stageId", $"Only the HR Manager can switch a candidate between paired stages. Not moved to {stage!.Name}: {string.Join(", ", switched)}.");
                    switchErr.ThrowIfAny();
                }
                if (backwards.Count > 0)
                {
                    var moveBack = new ValidationErrors();
                    moveBack.Add("stageId",
                        $"Only the HR Manager can move a candidate back to an earlier stage. Not moved to {stage!.Name}: {string.Join(", ", backwards)}.");
                    moveBack.ThrowIfAny();
                }
            }

            // Moving back, reopening a Rejected candidate or switching track (the HR Manager's corrections), agreed 23 Dec:
            // never below a round that is completed or has feedback in; the open rounds after the new stage are cancelled.
            var stageInfo = await _context.PipelineStages.ToDictionaryAsync(s => s.StageId, ct);
            var toCancel = new List<Interview>();
            if (stage!.StageId != PipelineIds.StageRejected)
            {
                var locked = new List<string>();
                foreach (var a in applications.Where(a => IsCorrection(a, stage)))
                {
                    var after = a.Interviews.Where(i => IsAfter(stageInfo[i.StageId], stage)).ToList();
                    var done = after.FirstOrDefault(i => i.Status == InterviewStatuses.Completed || i.Scorecards.Count > 0);
                    if (done is not null)
                        locked.Add($"{a.Candidate.FullName} ({stageInfo[done.StageId].Name} {(done.Status == InterviewStatuses.Completed ? "is completed" : "has feedback")})");
                    else
                        toCancel.AddRange(after);
                }
                if (locked.Count > 0)
                {
                    var lockErr = new ValidationErrors();
                    lockErr.Add("stageId",
                        $"A candidate cannot be moved back below a round that is completed or has feedback; move them back to that round or a later stage. Not moved to {stage.Name}: {string.Join(", ", locked)}.");
                    lockErr.ThrowIfAny();
                }
            }

            var today = AppClock.Today;
            var now = DateTime.UtcNow;
            var changed = 0;
            foreach (var a in applications)
            {
                if (a.StageId == stage!.StageId) continue;

                _context.StatusHistories.Add(new StatusHistory
                {
                    ApplicationId = a.ApplicationId,
                    FieldName = HistoryFields.Stage,
                    OldValue = a.PipelineStage?.Name,
                    NewValue = stage.Name,
                    ActionDate = today.ToDateTime(TimeOnly.MinValue),
                    ChangedBy = me.UserId
                });
                var switchedTrack = a.StageId is byte from && PipelineIds.Sibling(from) == stage.StageId;
                a.StageId = stage.StageId;
                if (stage.StageId == PipelineIds.StageClientSubmitted)
                {
                    a.SubmittedToClient = clientName;
                    a.SubmittedToClientOn = today;
                }
                // Back to Shortlisted / Interview Schedule, or switched to the in-house track: no client any more.
                else if (stage.StageId is PipelineIds.StageShortlisted or PipelineIds.StageInterviewScheduled
                         || (switchedTrack && !PipelineIds.IsClientStage(stage.StageId)))
                {
                    a.SubmittedToClient = null;
                    a.SubmittedToClientOn = null;
                }

                // A candidate in the pipeline has been spoken to.
                if (a.CallStatusId == PipelineIds.CallNotCalled)
                {
                    _context.StatusHistories.Add(new StatusHistory
                    {
                        ApplicationId = a.ApplicationId,
                        FieldName = HistoryFields.Call,
                        OldValue = "Not called",
                        NewValue = "Connected",
                        ActionDate = today.ToDateTime(TimeOnly.MinValue),
                        ChangedBy = me.UserId
                    });
                    a.CallStatusId = PipelineIds.CallConnected;
                    a.CallDate = today;
                }

                a.ModifiedBy = me.UserId;
                a.ModifiedOn = now;
                changed++;
            }

            // Rejected: their open interviews are cancelled, so no panel waits for them (agreed 23 Dec).
            // Moved back / reopened / switched: the open rounds after the new stage are cancelled.
            var cancelled = stage!.StageId == PipelineIds.StageRejected
                ? await OpenInterviews.CancelAsync(_context, applications.Select(a => a.ApplicationId).ToList(), PipelineMessages.CandidateRejected, me.UserId, ct)
                : OpenInterviews.Cancel(_context, toCancel, PipelineMessages.StageChangedByHr, me.UserId);

            await _context.SaveChangesAsync(ct); // one SaveChanges = one transaction for the whole selection

            _log.LogInformation("Pipeline stage set to {Stage} for {Changed} of {Selected} candidate(s) by user {UserId}; {Cancelled} open interview(s) cancelled",
                stage!.Name, changed, ids.Count, me.UserId, cancelled);
            return await GetItemsAsync(me, ids, ct);
        }

        /// <summary>
        /// Sends the profile to the client after internal Round 1 or Round 2 (agreed 23 Dec): the client name only, no date.
        /// After Round 1 the client's round is Client Round 2; after Round 2 the HR Round is the client's manager round.
        /// Only for client-hire requisitions, once that round is completed and recommended, and before the next round is booked.
        /// </summary>
        public async Task<PipelineItemDto> SubmitToClientAsync(int applicationId, SubmitToClientRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var errors = new ValidationErrors();
            var clientName = request?.ClientName?.Trim();
            if (string.IsNullOrEmpty(clientName)) errors.Add("clientName", "Enter the client the profile is sent to.");
            else if (clientName.Length > PipelineLimits.ClientNameMax) errors.Add("clientName", $"Keep the client name under {PipelineLimits.ClientNameMax} characters.");
            else if (TextRules.Problem(clientName, TextKind.Text) is { } clientProblem) errors.Add("clientName", clientProblem);
            errors.ThrowIfAny();

            var a = await PipelineQuery(me).AsTracking().FirstOrDefaultAsync(x => x.ApplicationId == applicationId, ct)
                ?? throw new DataNotFoundException("The candidate was not found in your pipeline.");
            var round = a.Interviews.FirstOrDefault(i => i.StageId == a.StageId);
            if (a.Requisition.HireType != HireTypes.Client) errors.Add("stageId", PipelineMessages.ClientHireOnly);
            else if (!string.IsNullOrWhiteSpace(a.SubmittedToClient))
                errors.Add("stageId", $"The profile is already with {a.SubmittedToClient}{(a.SubmittedToClientOn is DateOnly on ? $" (sent {on:dd MMM yyyy})" : string.Empty)}.");
            else if (a.StageId is not (PipelineIds.StageRound1 or PipelineIds.StageRound2))
                errors.Add("stageId", "A profile is sent to the client from Shortlisted (Client Submitted), or after internal Round 1 or Round 2.");
            else if (round is null || round.Status != InterviewStatuses.Completed)
                errors.Add("stageId", $"{a.PipelineStage?.Name} needs all its feedback before the profile goes to the client.");
            else if (PipelineIds.IsRejectedOutcome(round.Outcome))
                errors.Add("stageId", $"The panel did not recommend the candidate in {a.PipelineStage?.Name}, so the only next step is Rejected.");
            else if (a.Interviews.Any(i => PipelineIds.RoundLevel(i.StageId) > PipelineIds.RoundLevel(a.StageId!.Value)))
                errors.Add("stageId", "The next round is already booked. Cancel it first to send the profile to the client.");
            errors.ThrowIfAny();

            a.SubmittedToClient = clientName;
            a.SubmittedToClientOn = AppClock.Today;
            a.ModifiedBy = me.UserId;
            a.ModifiedOn = DateTime.UtcNow;
            await _context.SaveChangesAsync(ct);
            _log.LogInformation("Application {ApplicationId} submitted to client after {Stage} by user {UserId}", applicationId, a.PipelineStage?.Name, me.UserId);
            return (await GetItemsAsync(me, [applicationId], ct))[0];
        }

        public async Task<PipelineItemDto> SaveInterviewAsync(int applicationId, int stageId, SaveInterviewRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            if (stageId is < 0 or > byte.MaxValue || !PipelineIds.InterviewRounds.Contains((byte)stageId))
            {
                throw new DataNotFoundException("Interview details are kept only for interview rounds (Round 1, Client Round 1, Round 2, Client Round 2, HR Round).");
            }

            var errors = new ValidationErrors();
            if (request?.ScheduledAt is null) errors.Add("scheduledAt", "Enter the interview date and time.");
            var feedback = request?.Feedback?.Trim();
            if (string.IsNullOrEmpty(feedback)) feedback = null;
            if (feedback?.Length > PipelineLimits.Feedback) errors.Add("feedback", $"Keep the feedback under {PipelineLimits.Feedback} characters.");

            // Stored as India local time to the minute (same as the sample data).
            var at = request?.ScheduledAt;
            DateTime? scheduledAt = at is null ? null : new DateTime(at.Value.Year, at.Value.Month, at.Value.Day, at.Value.Hour, at.Value.Minute, 0, DateTimeKind.Unspecified);

            // Feedback only after the interview has happened (no ✔ for an interview still to come).
            if (feedback is not null && scheduledAt > AppClock.Now)
            {
                errors.Add("feedback", "Feedback can be added only after the interview time. Clear the feedback or correct the date.");
            }
            errors.ThrowIfAny();

            var exists = await PipelineQuery(me).AnyAsync(a => a.ApplicationId == applicationId, ct);
            if (!exists)
            {
                throw new DataNotFoundException("The candidate was not found in your pipeline.");
            }

            var interview = await _context.Interviews
                .AsTracking()
                .FirstOrDefaultAsync(i => i.ApplicationId == applicationId && i.StageId == (byte)stageId, ct);
            if (interview is null)
            {
                _context.Interviews.Add(new Interview
                {
                    ApplicationId = applicationId,
                    StageId = (byte)stageId,
                    ScheduledAt = scheduledAt!.Value,
                    Feedback = feedback,
                    CreatedBy = me.UserId
                });
            }
            else
            {
                interview.ScheduledAt = scheduledAt!.Value;
                interview.Feedback = feedback;
                interview.ModifiedBy = me.UserId;
                interview.ModifiedOn = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync(ct);

            _log.LogInformation("Interview round {StageId} saved for application {ApplicationId} by user {UserId}", stageId, applicationId, me.UserId);
            return (await GetItemsAsync(me, [applicationId], ct)).Single();
        }

        /// <summary>Shortlisted, active applications on requisitions the user may see, with everything the page shows.</summary>
        private IQueryable<CandidateApplication> PipelineQuery(UserDetail me) =>
            _context.CandidateApplications
                .Include(a => a.Candidate)
                .Include(a => a.Requisition)
                    .ThenInclude(r => r.Recruiter)
                .Include(a => a.PipelineStage)
                .Include(a => a.Interviews)
                    .ThenInclude(i => i.Stage)
                .Where(a => a.IsActive && a.ScreeningStatusId == PipelineIds.ScreeningShortlisted
                         && !a.Requisition.IsDeleted
                         && (me.IsHrManager || a.Requisition.RecruiterUserId == me.UserId));

        private async Task<List<PipelineItemDto>> GetItemsAsync(UserDetail me, List<int> applicationIds, CancellationToken ct)
        {
            var applications = await PipelineQuery(me)
                .Where(a => applicationIds.Contains(a.ApplicationId))
                .ToListAsync(ct);
            return _mapper.Map<List<PipelineItemDto>>(applications);
        }
    }
}
