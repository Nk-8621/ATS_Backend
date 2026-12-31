namespace Ats.Api.Logic.DTO
{
    /// <summary>GET /api/candidates: one row per application (a candidate on a requisition).</summary>
    public class CandidateListItemDto
    {
        public int ApplicationId { get; set; }
        public int CandidateId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal ExperienceYrs { get; set; }
        public string? CurrentCompany { get; set; }
        public string? Location { get; set; }
        public decimal? CtcLpa { get; set; }
        public decimal? ExpectedCtcLpa { get; set; }
        public string? NoticePeriod { get; set; }
        /// <summary>Only with the notice period "In notice period".</summary>
        public DateOnly? LastWorkingDay { get; set; }
        public decimal? RelevantExperienceYrs { get; set; }
        public string? PrimarySkills { get; set; }
        public string? SecondarySkills { get; set; }
        public string? PreferredLocation { get; set; }
        public string? AlternateMobile { get; set; }
        public short? YearOfPassing { get; set; }
        public string SourceName { get; set; } = string.Empty;
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int RecruiterUserId { get; set; }
        public string RecruiterName { get; set; } = string.Empty;
        public string CallStatus { get; set; } = string.Empty;
        public string ScreeningStatus { get; set; } = string.Empty;
        public byte? StageId { get; set; }
        public string? StageName { get; set; }
        public decimal? AtsScore { get; set; }
        public DateTime? CallbackAt { get; set; }
        public DateTime? KekaPushedOn { get; set; }
        public DateTime CreatedOn { get; set; }

        /// <summary>Always false in lists: deleted candidates (application made inactive) are left out.</summary>
        public bool IsDeleted { get; set; }
    }

    /// <summary>GET /api/candidates/{applicationId}: the candidate record page.</summary>
    public class CandidateDetailDto : CandidateListItemDto
    {
        public string? Qualification { get; set; }
        public string HireType { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public string RequisitionLocation { get; set; } = string.Empty;
        public string RequisitionStatus { get; set; } = string.Empty;
        public DocumentDto? Resume { get; set; }
        public DocumentDto? Pan { get; set; }
    }

    /// <summary>One event of a candidate's complete track (GET /api/candidates/{applicationId}/track). At is India local time.</summary>
    public class TrackEventDto
    {
        /// <summary>profile, call, screening, stage, interview, ats, keka</summary>
        public string Kind { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? Details { get; set; }
        public string ByName { get; set; } = string.Empty;
        public DateTime At { get; set; }
    }

    public class KpiValueDto
    {
        public string KpiCode { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public decimal? Target { get; set; }
        public decimal Actual { get; set; }
    }

    /// <summary>GET /api/kpis?month=yyyy-MM: monthly target vs actual per recruiter.</summary>
    public class RecruiterKpiDto
    {
        public int RecruiterUserId { get; set; }
        public string RecruiterName { get; set; } = string.Empty;
        public List<KpiValueDto> Kpis { get; set; } = [];
    }

    public class CountItemDto
    {
        public string Label { get; set; } = string.Empty;
        public int Count { get; set; }
    }

    public class RecruiterSummaryDto
    {
        public int RecruiterUserId { get; set; }
        public string RecruiterName { get; set; } = string.Empty;
        public int OpenRequisitions { get; set; }
        public int Profiles { get; set; }
        public int Shortlisted { get; set; }
        public int Interviewing { get; set; }
        public int Offered { get; set; }
        public int Joined { get; set; }
    }

    /// <summary>GET /api/dashboard: the role's headline numbers, funnel and what needs attention today.</summary>
    public class DashboardDto
    {
        public int OpenRequisitions { get; set; }
        public int OpenPositions { get; set; }
        public int ActiveCandidates { get; set; }
        public int ToCall { get; set; }
        public int CallbacksDue { get; set; }
        public int InterviewsToday { get; set; }
        public int PendingFeedback { get; set; }
        public int OffersOut { get; set; }
        public int JoinedThisMonth { get; set; }
        public List<CountItemDto> Funnel { get; set; } = [];
        public List<InterviewListItemDto> UpcomingInterviews { get; set; } = [];
        public List<CandidateListItemDto> CallbacksToday { get; set; } = [];
        public List<RecruiterSummaryDto> ByRecruiter { get; set; } = [];
    }

    public class SourceReportRowDto
    {
        public string SourceName { get; set; } = string.Empty;
        public int Profiles { get; set; }
        public int Shortlisted { get; set; }
        public int Interviewed { get; set; }
        public int Joined { get; set; }
    }

    public class RequisitionReportRowDto
    {
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string RecruiterName { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public int Openings { get; set; }
        public int Profiles { get; set; }
        public int Shortlisted { get; set; }
        public int Interviewed { get; set; }
        public int Offered { get; set; }
        public int Joined { get; set; }
        public int AgeDays { get; set; }
    }

    public class InterviewReportRowDto
    {
        public string RoundName { get; set; } = string.Empty;
        public int Scheduled { get; set; }
        public int Completed { get; set; }
        public int Cancelled { get; set; }
        public int NoShow { get; set; }
        public int Selected { get; set; }
        public int Rejected { get; set; }
    }

    /// <summary>GET /api/reports?from&amp;to: profiles added in the period and how far they got.</summary>
    public class ReportDto
    {
        public DateOnly From { get; set; }
        public DateOnly To { get; set; }
        public List<CountItemDto> Funnel { get; set; } = [];
        public List<SourceReportRowDto> BySource { get; set; } = [];
        public List<RequisitionReportRowDto> ByRequisition { get; set; } = [];
        public List<InterviewReportRowDto> Interviews { get; set; } = [];
        public List<RecruiterSummaryDto> ByRecruiter { get; set; } = [];
    }
}
