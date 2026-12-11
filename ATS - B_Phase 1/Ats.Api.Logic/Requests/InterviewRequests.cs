namespace Ats.Api.Logic.Requests
{
    /// <summary>New interview (POST) or edit (PUT; ApplicationId / StageId are ignored on edit).</summary>
    public class SaveInterviewDetailsRequest
    {
        public int? ApplicationId { get; set; }
        public int? StageId { get; set; }
        public string? RoundType { get; set; }
        public int? DurationMin { get; set; }
        public DateTime? ScheduledAt { get; set; }
        public string? Mode { get; set; }
        public string? Platform { get; set; }
        public string? MeetingLink { get; set; }
        public string? Location { get; set; }
        public string? ContactPhone { get; set; }
        public string? CandidateNote { get; set; }
        public string? PanelNote { get; set; }
        public List<int>? InterviewerIds { get; set; }
        /// <summary>Move a Shortlisted / Schedule Interview candidate to "Interview Scheduled" (new interviews only).</summary>
        public bool MoveToInterviewScheduled { get; set; } = true;
    }

    public class RescheduleInterviewRequest
    {
        public DateTime? ScheduledAt { get; set; }
        public int? DurationMin { get; set; }
        public string? Reason { get; set; }
        public string? Note { get; set; }
    }

    public class CancelInterviewRequest
    {
        public string? Reason { get; set; }
        /// <summary>true = the candidate did not join (only after the start time).</summary>
        public bool NoShow { get; set; }
    }

    public class RatingRequest
    {
        public string? Criterion { get; set; }
        public int? Rating { get; set; }
    }

    public class SaveScorecardRequest
    {
        public List<RatingRequest>? Ratings { get; set; }
        public int? OverallRating { get; set; }
        public string? Recommendation { get; set; }
        public string? Strengths { get; set; }
        public string? Improvements { get; set; }
        public string? Comments { get; set; }
    }
}
