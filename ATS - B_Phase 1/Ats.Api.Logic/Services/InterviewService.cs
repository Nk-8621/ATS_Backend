using System.Text.RegularExpressions;
using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Extensions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Requests;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository;
using Ats.Api.Repository.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Interview Management: scheduling with a panel, rescheduling, cancelling / no-show, scorecards per panel member
    /// and the panel decision. Rules:
    /// - Recruiters work on their own requisitions' candidates; the HR Manager on all.
    /// - One active interview per round (Round 1, Round 2, HR Round); cancelled / no-show rows stay as history.
    /// - A round can be scheduled only after the earlier rounds are Completed (all scorecards in).
    /// - Interviews start Monday to Saturday, 09:00 to 18:59 (India time), in the future, and must not clash
    ///   with another active interview of the candidate or of any panel member.
    /// - Scorecards open when the interview has ended. When every panel member's scorecard is in, the interview is
    ///   Completed and its outcome is the majority recommendation (a tie goes to the more cautious one).
    /// - Phase 1: the recruiter records the scorecard for each panel member (interviewers do not sign in yet).
    /// </summary>
    public sealed class InterviewService : IInterviewService
    {
        private readonly IApplicationDbContext _context;
        private readonly ILogger<InterviewService> _log;

        public InterviewService(IApplicationDbContext context, ILogger<InterviewService> log)
        {
            _context = context;
            _log = log;
        }

        /* ---------------------------------------------------------------- reads */

        public async Task<List<InterviewListItemDto>> GetInterviewsAsync(DateTime? from, DateTime? to, int? recruiterUserId, int? applicationId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var query = VisibleInterviews(me);
            if (from is not null) query = query.Where(i => i.ScheduledAt >= from);
            if (to is not null) query = query.Where(i => i.ScheduledAt < to);
            if (me.IsHrManager && recruiterUserId is not null) query = query.Where(i => i.Application.Requisition.RecruiterUserId == recruiterUserId);
            if (applicationId is not null) query = query.Where(i => i.ApplicationId == applicationId);

            var interviews = await IncludeForList(query).OrderBy(i => i.ScheduledAt).ToListAsync(ct);
            return interviews.Select(ToListItem).ToList();
        }

        public async Task<InterviewDetailDto> GetInterviewAsync(int interviewId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            return await LoadDetailAsync(me, interviewId, ct);
        }

        public async Task<List<SchedulableCandidateDto>> GetSchedulableAsync(CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var applications = await _context.CandidateApplications
                .Include(a => a.Candidate)
                .Include(a => a.Requisition)
                .Include(a => a.PipelineStage)
                .Include(a => a.Interviews)
                .Where(a => a.IsActive && a.ScreeningStatusId == PipelineIds.ScreeningShortlisted
                         && a.StageId != null
                         && ((a.StageId >= PipelineIds.StageShortlisted && a.StageId <= PipelineIds.StageHrRound)
                             || (a.StageId >= PipelineIds.FirstClientStage && a.StageId <= PipelineIds.LastClientStage))
                         && a.Requisition.Status != RequisitionStatus.Closed && !a.Requisition.IsDeleted
                         && (me.IsHrManager || a.Requisition.RecruiterUserId == me.UserId))
                .OrderBy(a => a.Candidate.FullName)
                .ToListAsync(ct);
            var stages = await StageNamesAsync(ct);

            var result = new List<SchedulableCandidateDto>();
            foreach (var a in applications)
            {
                // Rejected by a panel: the journey ends, no further round.
                if (a.Interviews.Any(i => i.Status == InterviewStatuses.Completed && PipelineIds.IsRejectedOutcome(i.Outcome))) continue;
                var level = NextLevel(a.Interviews);
                if (level is null) continue;
                var next = DefaultRound(level.Value, a);
                var last = a.Interviews.Where(i => PipelineIds.RoundLevel(i.StageId) < level).OrderByDescending(i => PipelineIds.RoundLevel(i.StageId)).FirstOrDefault();
                result.Add(new SchedulableCandidateDto
                {
                    ApplicationId = a.ApplicationId,
                    CandidateName = a.Candidate.FullName,
                    ExperienceYrs = a.Candidate.ExperienceYrs,
                    NoticePeriod = a.Candidate.NoticePeriod,
                    LastWorkingDay = a.Candidate.LastWorkingDay,
                    RequisitionId = a.RequisitionId,
                    ReqCode = a.Requisition.ReqCode,
                    Title = a.Requisition.Title,
                    ClientName = a.Requisition.ClientName,
                    StageName = a.PipelineStage?.Name ?? string.Empty,
                    NextStageId = next,
                    NextStageIds = PipelineIds.RoundsAtLevel(level.Value)
                        .Where(r => a.Requisition.HireType == HireTypes.Client || !PipelineIds.IsClientStage(r))
                        // Sent to the client: only the client's round at that step.
                        .Where(r => string.IsNullOrWhiteSpace(a.SubmittedToClient) || PipelineIds.RoundsAtLevel(level.Value).Count == 1 || PipelineIds.IsClientStage(r))
                        .Select(r => (int)r).ToList(),
                    NextRoundName = stages[next],
                    LastRoundSummary = last is null ? null : $"{stages[last.StageId]} · {last.Outcome}",
                    Mobile = a.Candidate.Mobile
                });
            }
            return result;
        }

        public async Task<List<InterviewerDto>> GetPanelAsync(CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            var now = AppClock.Now;
            var weekStart = now.Date.AddDays(-(((int)now.DayOfWeek + 6) % 7));
            var weekEnd = weekStart.AddDays(7);

            var interviewers = await _context.Interviewers.Where(i => i.IsActive).OrderBy(i => i.FullName).ToListAsync(ct);
            var panel = await _context.InterviewPanelMembers
                .Select(p => new { p.InterviewerId, p.Interview.ScheduledAt, p.Interview.DurationMin, p.Interview.Status, p.Interview.RoundType, Submitted = p.Interview.Scorecards.Any(s => s.InterviewerId == p.InterviewerId) })
                .ToListAsync(ct);
            var ratings = await _context.InterviewScorecards
                .GroupBy(s => s.InterviewerId)
                .Select(g => new { InterviewerId = g.Key, Avg = g.Average(s => (decimal)s.OverallRating) })
                .ToListAsync(ct);

            return interviewers.Select(i =>
            {
                var mine = panel.Where(p => p.InterviewerId == i.InterviewerId).ToList();
                return new InterviewerDto
                {
                    InterviewerId = i.InterviewerId,
                    FullName = i.FullName,
                    Title = i.Title,
                    Department = i.Department,
                    IsActive = i.IsActive,
                    ThisWeek = mine.Count(p => p.ScheduledAt >= weekStart && p.ScheduledAt < weekEnd),
                    Upcoming = mine.Count(p => p.ScheduledAt > now),
                    PendingFeedback = mine.Count(p => (p.Status == InterviewStatuses.Scheduled || p.Status == InterviewStatuses.Held) && p.ScheduledAt.AddMinutes(p.DurationMin) <= now && !p.Submitted),
                    AverageRatingGiven = ratings.FirstOrDefault(r => r.InterviewerId == i.InterviewerId)?.Avg is decimal avg ? Math.Round(avg, 1) : null,
                    RoundTypes = mine.Select(p => p.RoundType).Distinct().OrderBy(t => t).ToList()
                };
            }).ToList();
        }

        public async Task<List<BusySlotDto>> GetBusySlotsAsync(DateOnly date, CancellationToken ct)
        {
            CurrentUserContextHelper.GetRequiredUser();
            var start = date.ToDateTime(TimeOnly.MinValue);
            var end = start.AddDays(1);
            // Clash checks cover every active interview of the day (also other recruiters' ones: a panel member is shared).
            var interviews = await _context.Interviews
                .Where(i => i.ScheduledAt >= start && i.ScheduledAt < end)
                .Select(i => new
                {
                    i.InterviewId,
                    i.ApplicationId,
                    i.Application.Candidate.FullName,
                    Round = i.Stage.Name,
                    i.ScheduledAt,
                    i.DurationMin,
                    Panel = i.PanelMembers.Select(p => p.InterviewerId).ToList()
                })
                .ToListAsync(ct);
            return interviews.Select(i => new BusySlotDto
            {
                InterviewId = i.InterviewId,
                ApplicationId = i.ApplicationId,
                CandidateName = i.FullName,
                RoundName = i.Round,
                Start = i.ScheduledAt,
                End = i.ScheduledAt.AddMinutes(i.DurationMin),
                InterviewerIds = i.Panel
            }).ToList();
        }

        public async Task<List<CriterionDto>> GetCriteriaAsync(string roundType, int applicationId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var application = await VisibleApplications(me).Include(a => a.Requisition).ThenInclude(r => r.JobDescription)
                .FirstOrDefaultAsync(a => a.ApplicationId == applicationId, ct)
                ?? throw new DataNotFoundException("The candidate was not found.");
            if (!RoundTypes.All.Contains(roundType)) throw new DataNotFoundException("The round type was not found.");
            return await CriteriaForAsync(roundType, application.Requisition.JobDescription?.KeySkills, ct);
        }

        /* ---------------------------------------------------------------- schedule / edit / reschedule / cancel */

        public async Task<InterviewDetailDto> ScheduleAsync(SaveInterviewDetailsRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var errors = new ValidationErrors();
            if (request is null) { errors.Add("request", "Fill in the interview details."); errors.ThrowIfAny(); }

            // Tracked: booking may move the candidate to Interview Scheduled (the context reads without tracking by default).
            var application = request!.ApplicationId is null ? null : await VisibleApplications(me)
                .AsTracking()
                .Include(a => a.Candidate)
                .Include(a => a.Requisition)
                .Include(a => a.PipelineStage)
                .Include(a => a.Interviews)
                .FirstOrDefaultAsync(a => a.ApplicationId == request.ApplicationId, ct);
            if (application is null) errors.Add("applicationId", "Choose the candidate.");
            else
            {
                if (application.ScreeningStatusId != PipelineIds.ScreeningShortlisted || !PipelineIds.IsInterviewPhase(application.StageId))
                    errors.Add("applicationId", "Only shortlisted candidates who are still in the interview stages can be scheduled.");
                if (application.Requisition.Status == RequisitionStatus.Closed)
                    errors.Add("applicationId", "The requisition is closed.");

                var stageId = request.StageId;
                var level = stageId is >= 0 and <= byte.MaxValue ? PipelineIds.RoundLevel((byte)stageId.Value) : 0;
                if (level == 0)
                    errors.Add("stageId", "Choose the round: Round 1, Client Round 1, Round 2, Client Round 2 or HR Round.");
                else
                {
                    var round = (byte)stageId!.Value;
                    var stages = await StageNamesAsync(ct);
                    // Client rounds only for client-hire requisitions (agreed 23 Dec).
                    if (PipelineIds.IsClientStage(round) && application.Requisition.HireType != HireTypes.Client)
                        errors.Add("stageId", $"{PipelineMessages.ClientHireOnly} Book {stages[PipelineIds.Sibling(round) ?? round]} instead.");
                    // Sent to the client: the next step's round is the client's (agreed 23 Dec).
                    else if (!string.IsNullOrWhiteSpace(application.SubmittedToClient) && PipelineIds.Sibling(round) is byte clientRound
                             && PipelineIds.IsClientStage(clientRound))
                        errors.Add("stageId", $"The profile is with {application.SubmittedToClient}, so book {stages[clientRound]} instead.");
                    // Each interview step has one round: Round 1 or Client Round 1, Round 2 or Client Round 2, HR Round.
                    var taken = application.Interviews.FirstOrDefault(i => PipelineIds.RoundLevel(i.StageId) == level);
                    if (taken is not null)
                        errors.Add("stageId", taken.StageId == round
                            ? "This round is already scheduled. Reschedule it instead."
                            : $"{stages[taken.StageId]} is already booked for this candidate, so {stages[round]} cannot be booked as well.");
                    // The other round of a pair can be booked only when the candidate's own round is not active (e.g. it was cancelled).
                    else if (application.StageId is byte current && PipelineIds.Sibling(current) == round && application.Interviews.Any(i => i.StageId == current))
                        errors.Add("stageId", $"The candidate is at {stages[current]}, so {stages[round]} cannot be booked. Only the HR Manager can switch the stage first.");
                    var rejectedRound = application.Interviews.FirstOrDefault(i => i.Status == InterviewStatuses.Completed && PipelineIds.IsRejectedOutcome(i.Outcome));
                    if (rejectedRound is not null)
                        errors.Add("stageId", $"The panel rejected the candidate in {stages[rejectedRound.StageId]}, so no further round can be booked. Move the candidate to Rejected.");
                    for (var l = 1; l < level; l++)
                    {
                        if (!application.Interviews.Any(i => PipelineIds.RoundLevel(i.StageId) == l && i.Status == InterviewStatuses.Completed))
                        {
                            errors.Add("stageId", "The earlier rounds need all their scorecards before this round can be scheduled.");
                            break;
                        }
                    }
                }
            }

            var panel = await ValidateDetailsAsync(request, errors, application, null, ct);
            errors.ThrowIfAny();

            await using var tx = await _context.Database.BeginTransactionIfNoneAsync(ct);
            var interview = new Interview
            {
                ApplicationId = application!.ApplicationId,
                StageId = (byte)request.StageId!.Value,
                CreatedBy = me.UserId,
                Status = InterviewStatuses.Scheduled
            };
            ApplyDetails(interview, request, application.Candidate.Mobile);
            foreach (var (interviewerId, i) in panel.Select((p, i) => (p, i)))
            {
                interview.PanelMembers.Add(new InterviewPanelMember { InterviewerId = interviewerId, IsLead = i == 0 });
            }
            _context.Interviews.Add(interview);
            await _context.SaveChangesAsync(ct);

            var names = await InterviewerNamesAsync(panel, ct);
            AddEvent(interview.InterviewId, InterviewEventTypes.Scheduled, $"Scheduled for {Format(interview.ScheduledAt)} · {interview.RoundType} · {interview.Mode} · panel: {names}", me);

            // Booking a round moves the candidate to that round's stage (agreed 23 Dec): Round 1 booked -> stage Round 1, and so on.
            // Only forward, or to the other stage of the same step (e.g. Round 2 -> Client Round 2 when the client round is booked).
            var roundStage = await _context.PipelineStages.FirstAsync(s => s.StageId == interview.StageId, ct);
            var currentSort = application.PipelineStage?.SortOrder ?? 0;
            var isPairOfCurrent = application.StageId is byte stageNow && PipelineIds.Sibling(stageNow) == roundStage.StageId;
            if (application.StageId != roundStage.StageId && (currentSort < roundStage.SortOrder || isPairOfCurrent))
            {
                AddStageHistory(application.ApplicationId, application.PipelineStage?.Name, roundStage.Name, me);
                application.StageId = roundStage.StageId;
                // Booked a client round without going through Client Submitted: the client is the requisition's client.
                if (PipelineIds.IsClientStage(roundStage.StageId) && string.IsNullOrWhiteSpace(application.SubmittedToClient))
                {
                    application.SubmittedToClient = application.Requisition.ClientName;
                    application.SubmittedToClientOn ??= AppClock.Today;
                }
                application.ModifiedBy = me.UserId;
                application.ModifiedOn = DateTime.UtcNow;
            }
            await _context.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);

            _log.LogInformation("Interview {InterviewId} scheduled for application {ApplicationId} by user {UserId}", interview.InterviewId, application.ApplicationId, me.UserId);
            return await LoadDetailAsync(me, interview.InterviewId, ct);
        }

        public async Task<InterviewDetailDto> UpdateAsync(int interviewId, SaveInterviewDetailsRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var interview = await LoadForChangeAsync(me, interviewId, ct);
            var errors = new ValidationErrors();
            if (request is null) { errors.Add("request", "Fill in the interview details."); errors.ThrowIfAny(); }
            if (interview.Status != InterviewStatuses.Scheduled) errors.Add("interview", "Only a scheduled interview can be edited.");

            var panel = await ValidateDetailsAsync(request!, errors, interview.Application, interview, ct);
            var removedWithScorecard = interview.Scorecards.Where(s => !panel.Contains(s.InterviewerId)).ToList();
            if (removedWithScorecard.Count > 0) errors.Add("interviewerIds", "A panel member who already submitted a scorecard cannot be removed.");
            errors.ThrowIfAny();

            var oldAt = interview.ScheduledAt;
            ApplyDetails(interview, request!, interview.Application.Candidate.Mobile);
            foreach (var gone in interview.PanelMembers.Where(p => !panel.Contains(p.InterviewerId)).ToList())
            {
                interview.PanelMembers.Remove(gone);
            }
            foreach (var (interviewerId, i) in panel.Select((p, i) => (p, i)))
            {
                var member = interview.PanelMembers.FirstOrDefault(p => p.InterviewerId == interviewerId);
                if (member is null) interview.PanelMembers.Add(new InterviewPanelMember { InterviewId = interview.InterviewId, InterviewerId = interviewerId, IsLead = i == 0 });
                else member.IsLead = i == 0;
            }
            interview.ModifiedBy = me.UserId;
            interview.ModifiedOn = DateTime.UtcNow;
            if (oldAt != interview.ScheduledAt)
            {
                interview.RescheduleCount++;
                AddEvent(interview.InterviewId, InterviewEventTypes.Rescheduled, $"Rescheduled from {Format(oldAt)} to {Format(interview.ScheduledAt)} · details edited", me);
            }
            AddEvent(interview.InterviewId, InterviewEventTypes.Edited, $"Interview details updated · panel: {await InterviewerNamesAsync(panel, ct)}", me);
            await _context.SaveChangesAsync(ct);
            return await LoadDetailAsync(me, interviewId, ct);
        }

        public async Task<InterviewDetailDto> RescheduleAsync(int interviewId, RescheduleInterviewRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var interview = await LoadForChangeAsync(me, interviewId, ct);
            var errors = new ValidationErrors();
            if (!IsOpen(interview)) errors.Add("interview", "Only a scheduled interview can be rescheduled.");
            if (interview.Scorecards.Count > 0) errors.Add("interview", "Scorecards are already recorded for this interview.");
            var reason = Clean(request?.Reason);
            if (reason is null) errors.Add("reason", "Choose the reason for rescheduling.");
            else if (reason.Length > InterviewLimits.Reason) errors.Add("reason", $"Keep the reason under {InterviewLimits.Reason} characters.");
            var note = Clean(request?.Note);
            if (note?.Length > InterviewLimits.Reason) errors.Add("note", $"Keep the note under {InterviewLimits.Reason} characters.");
            var duration = request?.DurationMin ?? interview.DurationMin;
            ValidateSlot(request?.ScheduledAt, duration, errors);
            if (request?.ScheduledAt is not null && !errors.HasErrors)
                await ValidateClashesAsync(interview.ApplicationId, interview.PanelMembers.Select(p => p.InterviewerId).ToList(), request.ScheduledAt.Value, duration, interview.InterviewId, errors, ct);
            errors.ThrowIfAny();

            var oldAt = interview.ScheduledAt;
            interview.ScheduledAt = Minute(request!.ScheduledAt!.Value);
            interview.DurationMin = (short)duration;
            interview.RescheduleCount++;
            interview.Status = InterviewStatuses.Scheduled;
            interview.ModifiedBy = me.UserId;
            interview.ModifiedOn = DateTime.UtcNow;
            AddEvent(interview.InterviewId, InterviewEventTypes.Rescheduled, $"Rescheduled from {Format(oldAt)} to {Format(interview.ScheduledAt)} · {reason}{(note is null ? "" : " · " + note)}", me);
            await _context.SaveChangesAsync(ct);
            return await LoadDetailAsync(me, interviewId, ct);
        }

        public async Task<InterviewDetailDto> CancelAsync(int interviewId, CancelInterviewRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var interview = await LoadForChangeAsync(me, interviewId, ct);
            var errors = new ValidationErrors();
            var noShow = request?.NoShow == true;
            if (!IsOpen(interview)) errors.Add("interview", "Only a scheduled interview can be cancelled.");
            if (interview.Scorecards.Count > 0) errors.Add("interview", "Scorecards are already recorded for this interview.");
            if (noShow && interview.ScheduledAt > AppClock.Now) errors.Add("noShow", "A no-show can be marked only after the interview start time.");
            var reason = Clean(request?.Reason);
            if (reason is null) errors.Add("reason", "Choose the reason.");
            else if (reason.Length > InterviewLimits.Reason) errors.Add("reason", $"Keep the reason under {InterviewLimits.Reason} characters.");
            errors.ThrowIfAny();

            interview.Status = noShow ? InterviewStatuses.NoShow : InterviewStatuses.Cancelled;
            interview.CancelReason = reason;
            interview.CancelledOn = DateTime.UtcNow;
            interview.CancelledBy = me.UserId;
            AddEvent(interview.InterviewId, noShow ? InterviewEventTypes.NoShow : InterviewEventTypes.Cancelled, $"{(noShow ? "Marked as no-show" : "Cancelled")} · {reason}", me);
            await _context.SaveChangesAsync(ct);
            return await LoadDetailAsync(me, interviewId, ct);
        }

        /// <summary>
        /// Records that the interview took place, so the panel's scorecards can be added (agreed 23 Dec: the app no longer
        /// assumes an interview was held just because its time has passed). Allowed from the start time onward.
        /// </summary>
        public async Task<InterviewDetailDto> MarkHeldAsync(int interviewId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var interview = await LoadForChangeAsync(me, interviewId, ct);
            var errors = new ValidationErrors();
            if (interview.Status != InterviewStatuses.Scheduled) errors.Add("interview", "Only a scheduled interview can be recorded as held.");
            else if (interview.ScheduledAt > AppClock.Now) errors.Add("interview", "An interview can be recorded as held only after its start time.");
            errors.ThrowIfAny();

            interview.Status = InterviewStatuses.Held;
            interview.ModifiedBy = me.UserId;
            interview.ModifiedOn = DateTime.UtcNow;
            AddEvent(interview.InterviewId, InterviewEventTypes.Held, "Interview recorded as held", me);
            await _context.SaveChangesAsync(ct);
            return await LoadDetailAsync(me, interviewId, ct);
        }

        /// <summary>Scheduled, or recorded as held but with no scorecard yet: it can still be rescheduled, cancelled or marked as no-show.</summary>
        private static bool IsOpen(Interview interview) =>
            interview.Status == InterviewStatuses.Scheduled || (interview.Status == InterviewStatuses.Held && interview.Scorecards.Count == 0);

        /* ---------------------------------------------------------------- scorecards */

        public async Task<InterviewDetailDto> SaveScorecardAsync(int interviewId, int interviewerId, SaveScorecardRequest? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var interview = await LoadForChangeAsync(me, interviewId, ct);
            var errors = new ValidationErrors();
            if (interview.Status == InterviewStatuses.Scheduled) errors.Add("interview", "Record the interview status first: was the interview held?");
            else if (interview.Status is not (InterviewStatuses.Held or InterviewStatuses.Completed)) errors.Add("interview", "This interview was cancelled.");
            if (interview.ScheduledAt.AddMinutes(interview.DurationMin) > AppClock.Now) errors.Add("interview", "Scorecards open when the interview has ended.");
            if (!interview.PanelMembers.Any(p => p.InterviewerId == interviewerId)) errors.Add("interviewerId", "This person is not on the interview panel.");

            var criteria = await CriteriaForAsync(interview.RoundType, interview.Application.Requisition.JobDescription?.KeySkills, ct);
            var given = (request?.Ratings ?? [])
                .Where(r => !string.IsNullOrWhiteSpace(r.Criterion))
                .GroupBy(r => r.Criterion!.Trim(), StringComparer.OrdinalIgnoreCase)
                .ToDictionary(g => g.Key, g => g.Last().Rating, StringComparer.OrdinalIgnoreCase);
            if (criteria.Any(c => !given.TryGetValue(c.Name, out var v) || v is null || v < 1 || v > 5)) errors.Add("ratings", "Rate every criterion from 1 to 5.");
            if (request?.OverallRating is null || request.OverallRating < 1 || request.OverallRating > 5) errors.Add("overallRating", "Give an overall rating from 1 to 5.");
            if (request?.Recommendation is null || !Recommendations.CautiousFirst.Contains(request.Recommendation))
                errors.Add("recommendation", "Choose a recommendation: Strongly Recommend, Recommend or Not Recommend.");
            var strengths = Clean(request?.Strengths);
            if (strengths is null || strengths.Length < 5) errors.Add("strengths", "Add the strengths.");
            else if (strengths.Length > InterviewLimits.Strengths) errors.Add("strengths", $"Keep this under {InterviewLimits.Strengths} characters.");
            var improvements = Clean(request?.Improvements);
            if (improvements?.Length > InterviewLimits.Strengths) errors.Add("improvements", $"Keep this under {InterviewLimits.Strengths} characters.");
            var comments = Clean(request?.Comments);
            if (comments is null || comments.Length < InterviewLimits.MinComments) errors.Add("comments", $"Write a short summary (at least {InterviewLimits.MinComments} characters).");
            else if (comments.Length > InterviewLimits.Comments) errors.Add("comments", $"Keep the comments under {InterviewLimits.Comments} characters.");
            errors.ThrowIfAny();

            await using var tx = await _context.Database.BeginTransactionIfNoneAsync(ct);
            var card = interview.Scorecards.FirstOrDefault(s => s.InterviewerId == interviewerId);
            var isNew = card is null;
            if (card is null)
            {
                card = new InterviewScorecard { InterviewId = interview.InterviewId, InterviewerId = interviewerId, RecordedBy = me.UserId };
                interview.Scorecards.Add(card);
            }
            else
            {
                card.ModifiedOn = DateTime.UtcNow;
                card.Ratings.Clear();
            }
            card.OverallRating = (byte)request!.OverallRating!.Value;
            card.Recommendation = request.Recommendation!;
            card.Strengths = strengths!;
            card.Improvements = improvements;
            card.Comments = comments!;
            foreach (var c in criteria)
            {
                card.Ratings.Add(new ScorecardRating { Criterion = c.Name, IsRoleSpecific = c.IsRoleSpecific, Rating = (byte)given[c.Name]!.Value });
            }

            var interviewer = await _context.Interviewers.FirstAsync(i => i.InterviewerId == interviewerId, ct);
            AddEvent(interview.InterviewId, InterviewEventTypes.Feedback, $"Scorecard {(isNew ? "submitted" : "updated")} for {interviewer.FullName} · {card.Recommendation} ({card.OverallRating}/5)", me);
            Consolidate(interview, interviewerId, card);
            interview.ModifiedBy = me.UserId;
            interview.ModifiedOn = DateTime.UtcNow;
            await MoveToRejectedIfPanelRejectedAsync(interview, me, ct);
            await _context.SaveChangesAsync(ct);
            if (tx is not null) await tx.CommitAsync(ct);
            return await LoadDetailAsync(me, interviewId, ct);
        }

        /// <summary>
        /// The panel did not recommend the candidate (all scorecards in, outcome Not Recommend): the candidate moves to
        /// Rejected straight away and their other open interviews are cancelled (testing feedback, 29 Dec).
        /// The HR Manager can still move the candidate back if a scorecard is corrected later.
        /// </summary>
        private async Task MoveToRejectedIfPanelRejectedAsync(Interview interview, UserDetail me, CancellationToken ct)
        {
            var application = interview.Application;
            if (interview.Status != InterviewStatuses.Completed || !PipelineIds.IsRejectedOutcome(interview.Outcome)
                || application.StageId == PipelineIds.StageRejected) return;

            var stages = await StageNamesAsync(ct);
            AddStageHistory(application.ApplicationId, application.StageId is byte from ? stages.GetValueOrDefault(from) : null,
                stages.GetValueOrDefault(PipelineIds.StageRejected, "Rejected"), me);
            application.StageId = PipelineIds.StageRejected;
            application.ModifiedBy = me.UserId;
            application.ModifiedOn = DateTime.UtcNow;
            var cancelled = await OpenInterviews.CancelAsync(_context, [application.ApplicationId], PipelineMessages.CandidateRejected, me.UserId, ct);
            _log.LogInformation("Application {ApplicationId} moved to Rejected after the panel's Not Recommend in interview {InterviewId}; {Cancelled} open interview(s) cancelled",
                application.ApplicationId, interview.InterviewId, cancelled);
        }

        /// <summary>All scorecards in → Completed with the majority recommendation; otherwise back to Scheduled.</summary>
        private static void Consolidate(Interview interview, int savedInterviewerId, InterviewScorecard saved)
        {
            var cards = interview.Scorecards.ToList();
            var complete = interview.PanelMembers.All(p => cards.Any(c => c.InterviewerId == p.InterviewerId));
            if (!complete)
            {
                interview.Status = InterviewStatuses.Held;
                interview.Outcome = null;
                interview.Feedback = null;
                return;
            }
            var counts = cards.GroupBy(c => Recommendations.Current(c.Recommendation)).ToDictionary(g => g.Key, g => g.Count());
            string? best = null;
            foreach (var rec in Recommendations.CautiousFirst)
            {
                if (counts.TryGetValue(rec, out var n) && (best is null || n > counts[best])) best = rec;
            }
            interview.Status = InterviewStatuses.Completed;
            interview.Outcome = best;
            // Keeps the existing screens (pipeline ✔, status tracker) working: they read Feedback.
            var summary = string.Join("\n", cards.Select(c => $"{(c.InterviewerId == savedInterviewerId ? saved.Recommendation : c.Recommendation)} ({c.OverallRating}/5): {c.Comments}"));
            interview.Feedback = summary.Length > InterviewLimits.Feedback ? summary[..InterviewLimits.Feedback] : summary;
        }

        /* ---------------------------------------------------------------- validation */

        private async Task<List<int>> ValidateDetailsAsync(SaveInterviewDetailsRequest request, ValidationErrors errors, CandidateApplication? application, Interview? existing, CancellationToken ct)
        {
            if (request.RoundType is null || !RoundTypes.All.Contains(request.RoundType)) errors.Add("roundType", "Choose the round type.");
            var duration = request.DurationMin ?? 0;
            if (duration < InterviewLimits.MinDuration || duration > InterviewLimits.MaxDuration) errors.Add("durationMin", $"Duration must be {InterviewLimits.MinDuration} to {InterviewLimits.MaxDuration} minutes.");

            var timeChanged = existing is null || request.ScheduledAt is null || Minute(request.ScheduledAt.Value) != existing.ScheduledAt;
            if (timeChanged) ValidateSlot(request.ScheduledAt, duration, errors);

            if (request.Mode is null || !InterviewModes.All.Contains(request.Mode)) errors.Add("mode", "Choose the interview mode.");
            else if (request.Mode == InterviewModes.Online)
            {
                var link = Clean(request.MeetingLink);
                if (string.IsNullOrWhiteSpace(Clean(request.Platform))) errors.Add("platform", "Choose the meeting platform.");
                else if (Clean(request.Platform)!.Length > InterviewLimits.Platform) errors.Add("platform", "Keep the platform name short.");
                if (link is null || link.Length < 8) errors.Add("meetingLink", "Paste the meeting link.");
                else if (!Uri.TryCreate(link, UriKind.Absolute, out var uri) || (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp) || !uri.Host.Contains('.'))
                    errors.Add("meetingLink", "Paste the full meeting link, starting with https://");
                else if (link.Length > InterviewLimits.Link) errors.Add("meetingLink", $"Keep the link under {InterviewLimits.Link} characters.");
            }
            else if (request.Mode == InterviewModes.Offline)
            {
                var location = Clean(request.Location);
                if (location is null) errors.Add("location", "Choose the location.");
                else if (location.Length > InterviewLimits.Location) errors.Add("location", $"Keep the location under {InterviewLimits.Location} characters.");
            }
            else if (request.Mode == InterviewModes.Telephonic)
            {
                var phone = Clean(request.ContactPhone) ?? application?.Candidate.Mobile;
                if (phone is null || !Regex.IsMatch(phone, "^[6-9][0-9]{9}$")) errors.Add("contactPhone", "Enter a 10-digit mobile number starting with 6-9.");
            }
            if (Clean(request.CandidateNote)?.Length > InterviewLimits.Note) errors.Add("candidateNote", $"Keep the instructions under {InterviewLimits.Note} characters.");
            if (Clean(request.PanelNote)?.Length > InterviewLimits.Note) errors.Add("panelNote", $"Keep the panel note under {InterviewLimits.Note} characters.");

            var panel = (request.InterviewerIds ?? []).Distinct().ToList();
            if (panel.Count == 0) errors.Add("interviewerIds", "Pick at least one panel member.");
            else if (panel.Count > InterviewLimits.MaxPanel) errors.Add("interviewerIds", $"Pick up to {InterviewLimits.MaxPanel} panel members.");
            else
            {
                var active = await _context.Interviewers.Where(i => panel.Contains(i.InterviewerId) && i.IsActive).Select(i => i.InterviewerId).ToListAsync(ct);
                if (active.Count != panel.Count) errors.Add("interviewerIds", "Pick panel members from the list.");
            }

            if (!errors.HasErrors && application is not null && request.ScheduledAt is not null && (timeChanged || existing is not null))
                await ValidateClashesAsync(application.ApplicationId, panel, request.ScheduledAt.Value, duration, existing?.InterviewId, errors, ct);
            return panel;
        }

        private static void ValidateSlot(DateTime? scheduledAt, int duration, ValidationErrors errors)
        {
            if (scheduledAt is null) { errors.Add("scheduledAt", "Choose the date and time."); return; }
            var at = scheduledAt.Value;
            if (at <= AppClock.Now) errors.Add("scheduledAt", "Choose a time in the future.");
            else if (at.DayOfWeek == DayOfWeek.Sunday) errors.Add("scheduledAt", "Sunday is not a working day. Choose Monday to Saturday.");
            else if (at.Hour < InterviewLimits.FirstStartHour || at.Hour > InterviewLimits.LastStartHour) errors.Add("scheduledAt", "Choose a start time between 09:00 and 18:59.");
            if (duration < InterviewLimits.MinDuration || duration > InterviewLimits.MaxDuration) errors.Add("durationMin", $"Duration must be {InterviewLimits.MinDuration} to {InterviewLimits.MaxDuration} minutes.");
        }

        /// <summary>The candidate and every panel member must be free: no overlapping active interview.</summary>
        private async Task ValidateClashesAsync(int applicationId, List<int> panel, DateTime scheduledAt, int duration, int? skipInterviewId, ValidationErrors errors, CancellationToken ct)
        {
            var start = Minute(scheduledAt);
            var end = start.AddMinutes(duration);
            var dayStart = start.Date;
            var sameDay = await _context.Interviews
                .Where(i => i.ScheduledAt >= dayStart && i.ScheduledAt < dayStart.AddDays(1) && i.InterviewId != (skipInterviewId ?? 0))
                .Select(i => new { i.ApplicationId, i.ScheduledAt, i.DurationMin, Candidate = i.Application.Candidate.FullName, Panel = i.PanelMembers.Select(p => new { p.InterviewerId, p.Interviewer.FullName }).ToList() })
                .ToListAsync(ct);
            foreach (var i in sameDay.Where(i => start < i.ScheduledAt.AddMinutes(i.DurationMin) && i.ScheduledAt < end))
            {
                if (i.ApplicationId == applicationId)
                {
                    errors.Add("scheduledAt", $"The candidate already has an interview at {i.ScheduledAt:HH:mm}.");
                    return;
                }
                var busy = i.Panel.FirstOrDefault(p => panel.Contains(p.InterviewerId));
                if (busy is not null)
                {
                    errors.Add("scheduledAt", $"{busy.FullName} is in {i.Candidate}'s interview at {i.ScheduledAt:HH:mm}.");
                    return;
                }
            }
        }

        private static void ApplyDetails(Interview interview, SaveInterviewDetailsRequest request, string candidateMobile)
        {
            interview.RoundType = request.RoundType!;
            interview.DurationMin = (short)request.DurationMin!.Value;
            if (request.ScheduledAt is not null) interview.ScheduledAt = Minute(request.ScheduledAt.Value);
            interview.Mode = request.Mode!;
            interview.Platform = request.Mode == InterviewModes.Online ? Clean(request.Platform) : null;
            interview.MeetingLink = request.Mode == InterviewModes.Online ? Clean(request.MeetingLink) : null;
            interview.Location = request.Mode == InterviewModes.Offline ? Clean(request.Location) : null;
            interview.ContactPhone = request.Mode == InterviewModes.Telephonic ? Clean(request.ContactPhone) ?? candidateMobile : null;
            interview.CandidateNote = Clean(request.CandidateNote);
            interview.PanelNote = Clean(request.PanelNote);
        }

        /* ---------------------------------------------------------------- queries and mapping */

        private IQueryable<CandidateApplication> VisibleApplications(UserDetail me) =>
            _context.CandidateApplications.Where(a => a.IsActive && !a.Requisition.IsDeleted && (me.IsHrManager || a.Requisition.RecruiterUserId == me.UserId));

        /// <summary>Active and history rows (cancelled / no-show) of the user's candidates.</summary>
        private IQueryable<Interview> VisibleInterviews(UserDetail me) =>
            _context.Interviews.IgnoreQueryFilters()
                .Where(i => i.Application.IsActive && !i.Application.Requisition.IsDeleted
                         && (me.IsHrManager || i.Application.Requisition.RecruiterUserId == me.UserId));

        private static IQueryable<Interview> IncludeForList(IQueryable<Interview> query) =>
            query.AsSplitQuery()
                .Include(i => i.Stage)
                .Include(i => i.Application).ThenInclude(a => a.Candidate)
                .Include(i => i.Application).ThenInclude(a => a.PipelineStage)
                .Include(i => i.Application).ThenInclude(a => a.Requisition).ThenInclude(r => r.Recruiter)
                .Include(i => i.PanelMembers).ThenInclude(p => p.Interviewer)
                .Include(i => i.Scorecards);

        // Tracked: the caller changes the interview (edit, reschedule, cancel, scorecards) and saves it.
        // The context reads without tracking by default, so without AsTracking nothing would be saved.
        private async Task<Interview> LoadForChangeAsync(UserDetail me, int interviewId, CancellationToken ct) =>
            await VisibleInterviews(me)
                .AsTracking()
                .Include(i => i.Application).ThenInclude(a => a.Candidate)
                .Include(i => i.Application).ThenInclude(a => a.Requisition).ThenInclude(r => r.JobDescription)
                .Include(i => i.PanelMembers)
                .Include(i => i.Scorecards).ThenInclude(s => s.Ratings)
                .FirstOrDefaultAsync(i => i.InterviewId == interviewId, ct)
            ?? throw new DataNotFoundException("The interview was not found.");

        private async Task<InterviewDetailDto> LoadDetailAsync(UserDetail me, int interviewId, CancellationToken ct)
        {
            var interview = await IncludeForList(VisibleInterviews(me))
                .Include(i => i.Application).ThenInclude(a => a.Candidate).ThenInclude(c => c.Source)
                .Include(i => i.Application).ThenInclude(a => a.Requisition).ThenInclude(r => r.JobDescription!).ThenInclude(j => j.JdDocument)
                .Include(i => i.Scorecards).ThenInclude(s => s.Ratings)
                .Include(i => i.Scorecards).ThenInclude(s => s.Interviewer)
                .Include(i => i.Events).ThenInclude(e => e.CreatedByUser)
                .FirstOrDefaultAsync(i => i.InterviewId == interviewId, ct)
                ?? throw new DataNotFoundException("The interview was not found.");

            var a = interview.Application;
            var others = await IncludeForList(VisibleInterviews(me))
                .Where(i => i.ApplicationId == a.ApplicationId && i.InterviewId != interviewId)
                .OrderBy(i => i.ScheduledAt).ToListAsync(ct);
            var recorders = await _context.Users.Where(u => interview.Scorecards.Select(s => s.RecordedBy).Contains(u.UserId) || u.UserId == interview.CreatedBy)
                .ToDictionaryAsync(u => u.UserId, u => u.FullName, ct);
            var hasPan = await _context.Documents
                .AnyAsync(d => d.OwnerType == DocumentOwnerTypes.Candidate && d.OwnerId == a.CandidateId && d.DocType == DocumentTypes.Pan && !d.IsDeleted, ct);
            var hasResume = await CurrentResumes.ForApplicationAsync(_context, a.ApplicationId, a.CandidateId, ct) != null;

            var dto = new InterviewDetailDto();
            Fill(dto, interview);
            dto.CandidateNote = interview.CandidateNote;
            dto.PanelNote = interview.PanelNote;
            dto.ScheduledByName = recorders.GetValueOrDefault(interview.CreatedBy, string.Empty);
            dto.Candidate = new InterviewCandidateDto
            {
                Mobile = a.Candidate.Mobile,
                Email = a.Candidate.Email,
                Location = a.Candidate.Location,
                Qualification = a.Candidate.Qualification,
                CtcLpa = a.Candidate.CtcLpa,
                ExpectedCtcLpa = a.Candidate.ExpectedCtcLpa,
                NoticePeriod = a.Candidate.NoticePeriod,
                LastWorkingDay = a.Candidate.LastWorkingDay,
                SourceName = a.Candidate.Source.Name,
                AppliedOn = a.CreatedOn,
                HireType = a.Requisition.HireType,
                ClientName = a.Requisition.ClientName,
                RequisitionLocation = a.Requisition.Location,
                HasResume = hasResume,
                HasPan = hasPan,
                JdFileName = a.Requisition.JobDescription?.JdDocument is { IsDeleted: false } jdDoc ? jdDoc.OriginalFileName : null
            };
            dto.Criteria = await CriteriaForAsync(interview.RoundType, a.Requisition.JobDescription?.KeySkills, ct);
            dto.Scorecards = interview.Scorecards.OrderBy(s => s.RecordedOn).Select(s => new ScorecardDto
            {
                InterviewerId = s.InterviewerId,
                InterviewerName = s.Interviewer.FullName,
                OverallRating = s.OverallRating,
                Recommendation = s.Recommendation,
                Strengths = s.Strengths,
                Improvements = s.Improvements,
                Comments = s.Comments,
                RecordedByName = recorders.GetValueOrDefault(s.RecordedBy, string.Empty),
                RecordedOn = s.ModifiedOn ?? s.RecordedOn,
                Ratings = s.Ratings.Select(r => new RatingDto { Criterion = r.Criterion, IsRoleSpecific = r.IsRoleSpecific, Rating = r.Rating }).ToList()
            }).ToList();
            dto.Events = interview.Events.OrderByDescending(e => e.CreatedOn).Select(e => new InterviewEventDto
            {
                EventType = e.EventType,
                Details = e.Details,
                CreatedByName = e.CreatedByUser.FullName,
                CreatedOn = e.CreatedOn
            }).ToList();
            dto.OtherRounds = others.Select(ToListItem).ToList();
            return dto;
        }

        private static InterviewListItemDto ToListItem(Interview i)
        {
            var dto = new InterviewListItemDto();
            Fill(dto, i);
            return dto;
        }

        private static void Fill(InterviewListItemDto dto, Interview i)
        {
            var a = i.Application;
            dto.InterviewId = i.InterviewId;
            dto.ApplicationId = i.ApplicationId;
            dto.CandidateId = a.CandidateId;
            dto.CandidateName = a.Candidate.FullName;
            dto.ExperienceYrs = a.Candidate.ExperienceYrs;
            dto.CurrentCompany = a.Candidate.CurrentCompany;
            dto.RequisitionId = a.RequisitionId;
            dto.ReqCode = a.Requisition.ReqCode;
            dto.Title = a.Requisition.Title;
            dto.RecruiterUserId = a.Requisition.RecruiterUserId;
            dto.RecruiterName = a.Requisition.Recruiter.FullName;
            dto.CandidateStage = a.PipelineStage?.Name;
            dto.StageId = i.StageId;
            dto.RoundName = i.Stage.Name;
            dto.RoundType = i.RoundType;
            dto.ScheduledAt = i.ScheduledAt;
            dto.DurationMin = i.DurationMin;
            dto.Mode = i.Mode;
            dto.Platform = i.Platform;
            dto.MeetingLink = i.MeetingLink;
            dto.Location = i.Location;
            dto.ContactPhone = i.ContactPhone;
            dto.Status = i.Status;
            dto.RescheduleCount = i.RescheduleCount;
            dto.Outcome = i.Outcome;
            dto.AverageRating = i.Scorecards.Count == 0 ? null : Math.Round((decimal)i.Scorecards.Average(s => s.OverallRating), 1);
            dto.CancelReason = i.CancelReason;
            dto.CancelledOn = i.CancelledOn;
            dto.Panel = i.PanelMembers.OrderByDescending(p => p.IsLead).ThenBy(p => p.Interviewer?.FullName).Select(p => new PanelMemberDto
            {
                InterviewerId = p.InterviewerId,
                FullName = p.Interviewer?.FullName ?? string.Empty,
                Title = p.Interviewer?.Title,
                IsLead = p.IsLead,
                Submitted = i.Scorecards.Any(s => s.InterviewerId == p.InterviewerId)
            }).ToList();
        }

        private async Task<List<CriterionDto>> CriteriaForAsync(string roundType, string? jdKeySkills, CancellationToken ct)
        {
            var rows = await _context.EvaluationCriteria.Where(c => c.RoundType == roundType).OrderBy(c => c.SortOrder).ToListAsync(ct);
            var list = rows.Select(c => new CriterionDto { Name = c.Name, Hint = c.Hint, IsRoleSpecific = c.IsRoleSpecific }).ToList();
            // HR's 6 criteria for every round (20_hr_feedback_and_notice.sql); Technical and Client rounds also rate the JD key skills.
            if (roundType is RoundTypes.Technical or "Client" && !list.Any(c => c.IsRoleSpecific))
            {
                // Technical / Client rounds: the JD's key skills are the role-specific competencies.
                var skills = (jdKeySkills ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                    .Where(s => s.Length <= 100).Distinct(StringComparer.OrdinalIgnoreCase).Take(4).ToList();
                if (skills.Count == 0) skills.Add("Role knowledge");
                list.AddRange(skills.Where(s => !list.Any(c => c.Name.Equals(s, StringComparison.OrdinalIgnoreCase)))
                    .Select(s => new CriterionDto { Name = s, IsRoleSpecific = true }));
            }
            return list;
        }

        /// <summary>The first interview step (1-3) without an active interview, if every earlier step is Completed.</summary>
        private static int? NextLevel(IEnumerable<Interview> active)
        {
            var list = active.ToList();
            for (var level = 1; level <= PipelineIds.RoundLevels; level++)
            {
                var round = list.FirstOrDefault(i => PipelineIds.RoundLevel(i.StageId) == level);
                if (round is null) return level;
                if (round.Status != InterviewStatuses.Completed) return null;
            }
            return null;
        }

        /// <summary>The suggested round of a step: the client round when the candidate's stage or previous round is a client one.</summary>
        private static byte DefaultRound(int level, CandidateApplication application)
        {
            var rounds = PipelineIds.RoundsAtLevel(level);
            if (rounds.Count == 1 || application.Requisition.HireType != HireTypes.Client) return rounds[0];
            var client = !string.IsNullOrWhiteSpace(application.SubmittedToClient)
                || (application.StageId is byte stage && PipelineIds.IsClientStage(stage))
                || application.Interviews.Any(i => PipelineIds.RoundLevel(i.StageId) == level - 1 && PipelineIds.IsClientStage(i.StageId));
            return client ? rounds[1] : rounds[0];
        }

        private async Task<Dictionary<byte, string>> StageNamesAsync(CancellationToken ct) =>
            await _context.PipelineStages.ToDictionaryAsync(s => s.StageId, s => s.Name, ct);

        private async Task<string> InterviewerNamesAsync(List<int> ids, CancellationToken ct)
        {
            var names = await _context.Interviewers.Where(i => ids.Contains(i.InterviewerId)).ToDictionaryAsync(i => i.InterviewerId, i => i.FullName, ct);
            return string.Join(", ", ids.Select(id => names.GetValueOrDefault(id, "?")));
        }

        private void AddEvent(int interviewId, string type, string details, UserDetail me) =>
            _context.InterviewEvents.Add(new InterviewEvent
            {
                InterviewId = interviewId,
                EventType = type,
                Details = details.Length > 500 ? details[..500] : details,
                CreatedBy = me.UserId
            });

        private void AddStageHistory(int applicationId, string? oldStage, string newStage, UserDetail me) =>
            _context.StatusHistories.Add(new StatusHistory
            {
                ApplicationId = applicationId,
                FieldName = HistoryFields.Stage,
                OldValue = oldStage,
                NewValue = newStage,
                ActionDate = AppClock.Today.ToDateTime(TimeOnly.MinValue),
                ChangedBy = me.UserId
            });

        private static DateTime Minute(DateTime at) => new(at.Year, at.Month, at.Day, at.Hour, at.Minute, 0, DateTimeKind.Unspecified);

        private static string Format(DateTime at) => at.ToString("dd MMM yyyy, HH:mm");

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        // ------------------------------------------------------------------ panel members

        private static readonly Regex PanelNamePattern = new(@"^\p{L}[\p{L}\p{M} .-]*$", RegexOptions.Compiled);
        private static readonly Regex PanelEmailPattern = new(@"^[A-Za-z0-9_%+'-]+(\.[A-Za-z0-9_%+'-]+)*@[A-Za-z0-9-]+(\.[A-Za-z0-9-]+)*\.[A-Za-z]{2,}$", RegexOptions.Compiled);

        /// <summary>
        /// Adds an interview panel member (Sameer, 28 Dec): name required (letters, spaces, dots, hyphens; up to 100),
        /// title and department optional (up to 100), email optional (valid, unique among panel members).
        /// </summary>
        public async Task<InterviewerDto> AddPanelMemberAsync(AddPanelMemberDto? request, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var fullName = Clean(request?.FullName);
            var title = Clean(request?.Title);
            var department = Clean(request?.Department);
            var email = Clean(request?.Email)?.ToLowerInvariant();

            var errors = new ValidationErrors();
            if (fullName is null) errors.Add("fullName", "Enter the panel member's name.");
            else if (fullName.Length > 100) errors.Add("fullName", "Keep the name within 100 characters.");
            else if (!PanelNamePattern.IsMatch(fullName)) errors.Add("fullName", "Use letters only (spaces, dots and hyphens are allowed).");
            if (title?.Length > 100) errors.Add("title", "Keep the title within 100 characters.");
            if (department?.Length > 100) errors.Add("department", "Keep the department within 100 characters.");
            if (email is not null && (email.Length > 254 || !PanelEmailPattern.IsMatch(email))) errors.Add("email", "Enter a valid email address.");
            else if (email is not null && await _context.Interviewers.AnyAsync(i => i.Email != null && i.Email.ToLower() == email, ct))
                errors.Add("email", "A panel member with this email already exists.");
            errors.ThrowIfAny();

            var interviewer = new Interviewer
            {
                FullName = fullName!,
                Title = title,
                Department = department,
                Email = email,
                IsActive = true,
                CreatedOn = DateTime.UtcNow
            };
            _context.Interviewers.Add(interviewer);
            await _context.SaveChangesAsync(ct);
            _log.LogInformation("Panel member {InterviewerId} ({FullName}) added by user {UserId}", interviewer.InterviewerId, interviewer.FullName, me.UserId);

            return new InterviewerDto
            {
                InterviewerId = interviewer.InterviewerId,
                FullName = interviewer.FullName,
                Title = interviewer.Title,
                Department = interviewer.Department,
                IsActive = true,
                RoundTypes = []
            };
        }

        /// <summary>
        /// Removes a panel member from the panel (soft delete: IsActive = false). They stay on their past and already
        /// booked interviews, but can no longer be chosen for new ones.
        /// </summary>
        public async Task DeletePanelMemberAsync(int interviewerId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var interviewer = await _context.Interviewers.AsTracking()
                .FirstOrDefaultAsync(i => i.InterviewerId == interviewerId && i.IsActive, ct)
                ?? throw new DataNotFoundException("The panel member was not found.");
            interviewer.IsActive = false;
            await _context.SaveChangesAsync(ct);
            _log.LogInformation("Panel member {InterviewerId} ({FullName}) removed by user {UserId}", interviewer.InterviewerId, interviewer.FullName, me.UserId);
        }
    }
}
