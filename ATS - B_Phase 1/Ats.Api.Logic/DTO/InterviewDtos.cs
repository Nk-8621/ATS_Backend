namespace Ats.Api.Logic.DTO
{
    public class PanelMemberDto
    {
        public int InterviewerId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Title { get; set; }
        public bool IsLead { get; set; }
        public bool Submitted { get; set; }
    }

    /// <summary>One interview in lists and calendars (active and history).</summary>
    public class InterviewListItemDto
    {
        public int InterviewId { get; set; }
        public int ApplicationId { get; set; }
        public int CandidateId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public decimal ExperienceYrs { get; set; }
        public string? CurrentCompany { get; set; }
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int RecruiterUserId { get; set; }
        public string RecruiterName { get; set; } = string.Empty;
        public string? CandidateStage { get; set; }
        public int StageId { get; set; }
        public string RoundName { get; set; } = string.Empty;
        public string RoundType { get; set; } = string.Empty;
        public DateTime ScheduledAt { get; set; }
        public int DurationMin { get; set; }
        public string Mode { get; set; } = string.Empty;
        public string? Platform { get; set; }
        public string? MeetingLink { get; set; }
        public string? Location { get; set; }
        public string? ContactPhone { get; set; }
        public string Status { get; set; } = string.Empty;
        public int RescheduleCount { get; set; }
        public string? Outcome { get; set; }
        public decimal? AverageRating { get; set; }
        public string? CancelReason { get; set; }
        public DateTime? CancelledOn { get; set; }
        public List<PanelMemberDto> Panel { get; set; } = [];
    }

    public class CriterionDto
    {
        public string Name { get; set; } = string.Empty;
        public string? Hint { get; set; }
        public bool IsRoleSpecific { get; set; }
    }

    public class RatingDto
    {
        public string Criterion { get; set; } = string.Empty;
        public bool IsRoleSpecific { get; set; }
        public int Rating { get; set; }
    }

    public class ScorecardDto
    {
        public int InterviewerId { get; set; }
        public string InterviewerName { get; set; } = string.Empty;
        public int OverallRating { get; set; }
        public string Recommendation { get; set; } = string.Empty;
        public string Strengths { get; set; } = string.Empty;
        public string? Improvements { get; set; }
        public string Comments { get; set; } = string.Empty;
        public string RecordedByName { get; set; } = string.Empty;
        public DateTime RecordedOn { get; set; }
        public List<RatingDto> Ratings { get; set; } = [];
    }

    public class InterviewEventDto
    {
        public string EventType { get; set; } = string.Empty;
        public string Details { get; set; } = string.Empty;
        public string CreatedByName { get; set; } = string.Empty;
        public DateTime CreatedOn { get; set; }
    }

    public class InterviewCandidateDto
    {
        public string Mobile { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public string? Location { get; set; }
        public string? Qualification { get; set; }
        public decimal? CtcLpa { get; set; }
        public decimal? ExpectedCtcLpa { get; set; }
        public string? NoticePeriod { get; set; }
        public DateOnly? LastWorkingDay { get; set; }
        public string SourceName { get; set; } = string.Empty;
        public DateTime AppliedOn { get; set; }
        public string HireType { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public string RequisitionLocation { get; set; } = string.Empty;
        public bool HasResume { get; set; }
        public bool HasPan { get; set; }
        /// <summary>The requisition's JD file name, if one is attached (Download JD with the interview invite).</summary>
        public string? JdFileName { get; set; }
    }

    /// <summary>Everything the interview details page shows.</summary>
    public class InterviewDetailDto : InterviewListItemDto
    {
        public string? CandidateNote { get; set; }
        public string? PanelNote { get; set; }
        public string ScheduledByName { get; set; } = string.Empty;
        public InterviewCandidateDto Candidate { get; set; } = new();
        public List<CriterionDto> Criteria { get; set; } = [];
        public List<ScorecardDto> Scorecards { get; set; } = [];
        public List<InterviewEventDto> Events { get; set; } = [];
        /// <summary>The candidate's other interviews for this application (all rounds, incl. cancelled).</summary>
        public List<InterviewListItemDto> OtherRounds { get; set; } = [];
    }

    public class InterviewerDto
    {
        public int InterviewerId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string? Title { get; set; }
        public string? Department { get; set; }
        /// <summary>False for a panel member who was removed (kept for past interviews).</summary>
        public bool IsActive { get; set; }
        public int ThisWeek { get; set; }
        public int Upcoming { get; set; }
        public int PendingFeedback { get; set; }
        public decimal? AverageRatingGiven { get; set; }
        public List<string> RoundTypes { get; set; } = [];
    }

    /// <summary>An active interview's time slot, for clash checks in the scheduling form.</summary>
    public class BusySlotDto
    {
        public int InterviewId { get; set; }
        public int ApplicationId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public string RoundName { get; set; } = string.Empty;
        public DateTime Start { get; set; }
        public DateTime End { get; set; }
        public List<int> InterviewerIds { get; set; } = [];
    }

    /// <summary>A candidate who can be scheduled for the next round.</summary>
    public class SchedulableCandidateDto
    {
        public int ApplicationId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public decimal ExperienceYrs { get; set; }
        public string? NoticePeriod { get; set; }
        public DateOnly? LastWorkingDay { get; set; }
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public string StageName { get; set; } = string.Empty;
        public int NextStageId { get; set; }
        /// <summary>The rounds that can be booked as the next step (Round 1 and Client Round 1, Round 2 and Client Round 2, or HR Round).</summary>
        public List<int> NextStageIds { get; set; } = [];
        public string NextRoundName { get; set; } = string.Empty;
        public string? LastRoundSummary { get; set; }
        public string Mobile { get; set; } = string.Empty;
    }
}
