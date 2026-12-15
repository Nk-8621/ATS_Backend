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
    public class PipelineService : IPipelineService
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
            var stages = await _context.PipelineStages.OrderBy(s => s.SortOrder).ThenBy(s => s.StageId).ToListAsync(ct);
            return _mapper.Map<List<PipelineStageDto>>(stages);
        }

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
            errors.ThrowIfAny();

            var applications = await _context.CandidateApplications
                .AsTracking()
                .Include(a => a.PipelineStage)
                .Include(a => a.Candidate)
                .Include(a => a.Interviews)
                .Where(a => ids.Contains(a.ApplicationId) && a.IsActive && a.ScreeningStatusId == PipelineIds.ScreeningShortlisted
                         && !a.Requisition.IsDeleted
                         && (me.IsHrManager || a.Requisition.RecruiterUserId == me.UserId))
                .ToListAsync(ct);
            if (applications.Count != ids.Count)
            {
                throw new DataNotFoundException("One or more selected candidates were not found in your pipeline. Refresh and try again.");
            }

            // Rejected by an interview panel: the journey ends, so the only move left is to Rejected (for everyone).
            if (stage!.StageId != PipelineIds.StageRejected)
            {
                var panelRejected = applications
                    .Where(a => a.Interviews.Any(i => i.Status == InterviewStatuses.Completed && i.Outcome == PipelineIds.OutcomeRejected))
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
                a.StageId = stage.StageId;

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

            await _context.SaveChangesAsync(ct); // one SaveChanges = one transaction for the whole selection

            _log.LogInformation("Pipeline stage set to {Stage} for {Changed} of {Selected} candidate(s) by user {UserId}",
                stage!.Name, changed, ids.Count, me.UserId);
            return await GetItemsAsync(me, ids, ct);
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
