using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Common.Constants;
using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Responses;
using Ats.Api.Repository;
using Microsoft.EntityFrameworkCore;

namespace Ats.Api.Logic.Services
{
    /// <summary>
    /// Dashboard (today's numbers and to-dos) and reports (profiles added in a period and how far they got).
    /// Recruiters see their own requisitions; the HR Manager sees all, optionally one recruiter.
    /// Phase 1 volumes are small, so rows are read once and counted in memory.
    /// </summary>
    public sealed class ReportService : IReportService
    {
        private readonly IApplicationDbContext _context;
        private readonly IInterviewService _interviews;
        private readonly ICandidateService _candidates;

        public ReportService(IApplicationDbContext context, IInterviewService interviews, ICandidateService candidates)
        {
            _context = context;
            _interviews = interviews;
            _candidates = candidates;
        }

        private sealed record AppRow(int ApplicationId, int RequisitionId, int RecruiterUserId, string SourceName, bool Called, bool Connected,
            byte CallStatusId, byte ScreeningStatusId, byte? StageId, DateTime CreatedOn, DateTime? CallbackAt, bool Interviewed);

        private sealed record ReqRow(int RequisitionId, string ReqCode, string Title, int RecruiterUserId, string RecruiterName, string Status, int Openings, DateOnly StartDate, DateOnly? EndDate);

        public async Task<DashboardDto> GetDashboardAsync(int? recruiterUserId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var owner = Owner(me, recruiterUserId);
            var reqs = await RequisitionsAsync(owner, ct);
            var apps = await ApplicationsAsync(owner, null, null, ct);
            var now = AppClock.Now;
            var today = now.Date;
            var monthStart = new DateTime(today.Year, today.Month, 1);

            var interviewsToday = await _context.Interviews
                .CountAsync(i => i.ScheduledAt >= today && i.ScheduledAt < today.AddDays(1) && (owner == null || i.Application.Requisition.RecruiterUserId == owner) && i.Application.IsActive, ct);
            var pendingFeedback = await _context.Interviews
                .Where(i => i.Status == InterviewStatuses.Scheduled && i.Application.IsActive && (owner == null || i.Application.Requisition.RecruiterUserId == owner))
                .Select(i => new { i.ScheduledAt, i.DurationMin }).ToListAsync(ct);
            var joinedThisMonth = await _context.StatusHistories
                .Where(h => h.FieldName == HistoryFields.Stage && h.NewValue == "Joined" && h.ActionDate >= monthStart && (owner == null || h.CandidateApplication.Requisition.RecruiterUserId == owner))
                .Select(h => h.ApplicationId).Distinct().CountAsync(ct);

            var upcoming = (await _interviews.GetInterviewsAsync(now, today.AddDays(8), owner, null, ct))
                .Where(i => i.Status == InterviewStatuses.Scheduled).Take(ReportLimits.UpcomingInterviews).ToList();
            var callbacks = (await _candidates.GetCandidatesAsync(null, owner, ct))
                .Where(c => c.CallbackAt is not null && c.CallbackAt < today.AddDays(1)).OrderBy(c => c.CallbackAt).Take(10).ToList();

            var openReqs = reqs.Where(r => r.Status != RequisitionStatus.Closed).ToList();
            return new DashboardDto
            {
                OpenRequisitions = openReqs.Count,
                OpenPositions = openReqs.Sum(r => Math.Max(0, r.Openings - apps.Count(a => a.RequisitionId == r.RequisitionId && a.StageId == PipelineIds.StageJoined))),
                ActiveCandidates = apps.Count(a => a.ScreeningStatusId != 3 && a.StageId is not (PipelineIds.StageRejected or PipelineIds.StageJoined)),
                ToCall = apps.Count(a => a.CallStatusId == PipelineIds.CallNotCalled && a.ScreeningStatusId == 1),
                CallbacksDue = apps.Count(a => a.CallbackAt is not null && a.CallbackAt < today.AddDays(1)),
                InterviewsToday = interviewsToday,
                PendingFeedback = pendingFeedback.Count(i => i.ScheduledAt.AddMinutes(i.DurationMin) <= now),
                OffersOut = apps.Count(a => a.StageId == PipelineIds.StageOffered),
                JoinedThisMonth = joinedThisMonth,
                Funnel = Funnel(apps),
                UpcomingInterviews = upcoming,
                CallbacksToday = callbacks,
                ByRecruiter = me.IsHrManager && owner is null ? ByRecruiter(reqs, apps) : []
            };
        }

        public async Task<NavCountsDto> GetNavCountsAsync(CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var owner = Owner(me, null);
            var now = AppClock.Now;

            var reqs = await _context.Requisitions.AsNoTracking()
                .Where(r => !r.IsDeleted && r.Status != RequisitionStatus.Closed && (owner == null || r.RecruiterUserId == owner))
                .Select(r => new { r.RequisitionId, HasJd = r.JobDescription != null })
                .ToListAsync(ct);
            var apps = await _context.CandidateApplications.AsNoTracking()
                .Where(a => a.IsActive && !a.Requisition.IsDeleted && (owner == null || a.Requisition.RecruiterUserId == owner))
                .Select(a => new { a.ScreeningStatusId, a.StageId, a.KekaPushedOn })
                .ToListAsync(ct);
            var scheduled = await _context.Interviews.AsNoTracking()
                .Where(i => i.Status == InterviewStatuses.Scheduled && i.Application.IsActive && (owner == null || i.Application.Requisition.RecruiterUserId == owner))
                .Select(i => new { i.ScheduledAt, i.DurationMin })
                .ToListAsync(ct);

            return new NavCountsDto
            {
                Requisitions = reqs.Count,
                MissingJd = reqs.Count(r => !r.HasJd),
                Screening = apps.Count(a => a.ScreeningStatusId == 1),
                Pipeline = apps.Count(a => a.ScreeningStatusId == PipelineIds.ScreeningShortlisted && a.StageId is not null
                    && a.StageId is not (PipelineIds.StageJoined or PipelineIds.StageRejected)),
                PendingFeedback = scheduled.Count(i => i.ScheduledAt.AddMinutes(i.DurationMin) <= now),
                Onboarding = apps.Count(a => a.StageId is PipelineIds.StageSelected or PipelineIds.StageOffered
                    || (a.StageId == PipelineIds.StageJoined && a.KekaPushedOn is null))
            };
        }

        public async Task<ReportDto> GetReportAsync(DateOnly? from, DateOnly? to, int? recruiterUserId, CancellationToken ct)
        {
            var me = CurrentUserContextHelper.GetRequiredUser();
            var owner = Owner(me, recruiterUserId);
            var end = to ?? AppClock.Today;
            var start = from ?? end.AddDays(-29);
            var errors = new ValidationErrors();
            if (start > end) errors.Add("from", "The start date must be on or before the end date.");
            else if (end.DayNumber - start.DayNumber >= ReportLimits.MaxRangeDays) errors.Add("from", "Choose a period of one year or less.");
            errors.ThrowIfAny();

            var startAt = start.ToDateTime(TimeOnly.MinValue);
            var endAt = end.AddDays(1).ToDateTime(TimeOnly.MinValue);
            var reqs = await RequisitionsAsync(owner, ct);
            var apps = await ApplicationsAsync(owner, startAt, endAt, ct);

            var interviews = await _context.Interviews.IgnoreQueryFilters()
                .Where(i => i.ScheduledAt >= startAt && i.ScheduledAt < endAt && i.Application.IsActive && !i.Application.Requisition.IsDeleted
                         && (owner == null || i.Application.Requisition.RecruiterUserId == owner))
                .Select(i => new { i.StageId, Round = i.Stage.Name, StageOrder = i.Stage.SortOrder, i.Status, i.Outcome })
                .ToListAsync(ct);

            return new ReportDto
            {
                From = start,
                To = end,
                Funnel = Funnel(apps),
                BySource = apps.GroupBy(a => a.SourceName).OrderByDescending(g => g.Count()).Select(g => new SourceReportRowDto
                {
                    SourceName = g.Key,
                    Profiles = g.Count(),
                    Shortlisted = g.Count(a => a.ScreeningStatusId == PipelineIds.ScreeningShortlisted),
                    Interviewed = g.Count(a => a.Interviewed),
                    Joined = g.Count(a => a.StageId == PipelineIds.StageJoined)
                }).ToList(),
                ByRequisition = reqs.Where(r => r.EndDate is null || r.EndDate >= start).Select(r =>
                {
                    var mine = apps.Where(a => a.RequisitionId == r.RequisitionId).ToList();
                    return new RequisitionReportRowDto
                    {
                        RequisitionId = r.RequisitionId,
                        ReqCode = r.ReqCode,
                        Title = r.Title,
                        RecruiterName = r.RecruiterName,
                        Status = r.Status,
                        Openings = r.Openings,
                        Profiles = mine.Count,
                        Shortlisted = mine.Count(a => a.ScreeningStatusId == PipelineIds.ScreeningShortlisted),
                        Interviewed = mine.Count(a => a.Interviewed),
                        Offered = mine.Count(a => a.StageId is PipelineIds.StageOffered or PipelineIds.StageJoined),
                        Joined = mine.Count(a => a.StageId == PipelineIds.StageJoined),
                        AgeDays = (r.EndDate ?? AppClock.Today).DayNumber - r.StartDate.DayNumber
                    };
                }).ToList(),
                Interviews = interviews.GroupBy(i => new { i.StageId, i.Round, i.StageOrder }).OrderBy(g => g.Key.StageOrder).ThenBy(g => g.Key.StageId).Select(g => new InterviewReportRowDto
                {
                    RoundName = g.Key.Round,
                    Scheduled = g.Count(),
                    Completed = g.Count(i => i.Status == InterviewStatuses.Completed),
                    Cancelled = g.Count(i => i.Status == InterviewStatuses.Cancelled),
                    NoShow = g.Count(i => i.Status == InterviewStatuses.NoShow),
                    // Cleared = recommended (Selected / Further round on feedback given before 23 Dec).
                    Selected = g.Count(i => i.Status == InterviewStatuses.Completed && i.Outcome is not null && !PipelineIds.IsRejectedOutcome(i.Outcome) && i.Outcome != "On hold"),
                    Rejected = g.Count(i => PipelineIds.IsRejectedOutcome(i.Outcome))
                }).ToList(),
                ByRecruiter = me.IsHrManager && owner is null ? ByRecruiter(reqs, apps) : []
            };
        }

        /* ---------------------------------------------------------------- helpers */

        /// <summary>Whose data: a recruiter always their own; the HR Manager all, or the recruiter asked for.</summary>
        private static int? Owner(UserDetail me, int? recruiterUserId) => me.IsHrManager ? recruiterUserId : me.UserId;

        private async Task<List<ReqRow>> RequisitionsAsync(int? owner, CancellationToken ct) =>
            await _context.Requisitions.AsNoTracking()
                .Where(r => !r.IsDeleted && (owner == null || r.RecruiterUserId == owner))
                .OrderBy(r => r.RequisitionId)
                .Select(r => new ReqRow(r.RequisitionId, r.ReqCode, r.Title, r.RecruiterUserId, r.Recruiter.FullName, r.Status, r.Openings, r.StartDate, r.EndDate))
                .ToListAsync(ct);

        private async Task<List<AppRow>> ApplicationsAsync(int? owner, DateTime? createdFrom, DateTime? createdTo, CancellationToken ct)
        {
            var query = _context.CandidateApplications.AsNoTracking()
                .Where(a => a.IsActive && !a.Requisition.IsDeleted && (owner == null || a.Requisition.RecruiterUserId == owner));
            if (createdFrom is not null) query = query.Where(a => a.CreatedOn >= createdFrom && a.CreatedOn < createdTo);
            return await query.Select(a => new AppRow(
                    a.ApplicationId, a.RequisitionId, a.Requisition.RecruiterUserId, a.Candidate.Source.Name,
                    a.CallStatus.CountsAsCalled, a.CallStatus.CountsAsConnected, a.CallStatusId, a.ScreeningStatusId, a.StageId,
                    a.CreatedOn, a.CallbackAt, a.Interviews.Any(i => i.Status == InterviewStatuses.Completed)))
                .ToListAsync(ct);
        }

        private static List<CountItemDto> Funnel(List<AppRow> apps) =>
        [
            new() { Label = "Profiles", Count = apps.Count },
            new() { Label = "Called", Count = apps.Count(a => a.Called) },
            new() { Label = "Connected", Count = apps.Count(a => a.Connected) },
            new() { Label = "Shortlisted", Count = apps.Count(a => a.ScreeningStatusId == PipelineIds.ScreeningShortlisted) },
            new() { Label = "Interviewed", Count = apps.Count(a => a.Interviewed) },
            new() { Label = "Selected", Count = apps.Count(a => a.StageId is PipelineIds.StageSelected or PipelineIds.StageOffered or PipelineIds.StageJoined) },
            new() { Label = "Offered", Count = apps.Count(a => a.StageId is PipelineIds.StageOffered or PipelineIds.StageJoined) },
            new() { Label = "Joined", Count = apps.Count(a => a.StageId == PipelineIds.StageJoined) }
        ];

        private static List<RecruiterSummaryDto> ByRecruiter(List<ReqRow> reqs, List<AppRow> apps) =>
            reqs.GroupBy(r => new { r.RecruiterUserId, r.RecruiterName }).OrderBy(g => g.Key.RecruiterName).Select(g =>
            {
                var mine = apps.Where(a => a.RecruiterUserId == g.Key.RecruiterUserId).ToList();
                return new RecruiterSummaryDto
                {
                    RecruiterUserId = g.Key.RecruiterUserId,
                    RecruiterName = g.Key.RecruiterName,
                    OpenRequisitions = g.Count(r => r.Status != RequisitionStatus.Closed),
                    Profiles = mine.Count,
                    Shortlisted = mine.Count(a => a.ScreeningStatusId == PipelineIds.ScreeningShortlisted),
                    Interviewing = mine.Count(a => PipelineIds.IsInInterview(a.StageId)),
                    Offered = mine.Count(a => a.StageId == PipelineIds.StageOffered),
                    Joined = mine.Count(a => a.StageId == PipelineIds.StageJoined)
                };
            }).ToList();
    }
}
