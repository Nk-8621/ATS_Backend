namespace Ats.Api.Logic.DTO
{
    /// <summary>One shortlisted candidate on the Interview Pipeline.</summary>
    public class PipelineItemDto
    {
        public int ApplicationId { get; set; }
        public int CandidateId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public int RecruiterUserId { get; set; }
        public string RecruiterName { get; set; } = string.Empty;
        public int StageId { get; set; }
        public string StageName { get; set; } = string.Empty;

        /// <summary>Client the profile was sent to (Client Submitted and the client rounds).</summary>
        public string? SubmittedToClient { get; set; }

        /// <summary>The requisition's client, used to prefill the client name.</summary>
        public string? RequisitionClientName { get; set; }

        /// <summary>True when the requisition is a client hire: only then are Client Submitted and the client rounds offered.</summary>
        public bool IsClientHire { get; set; }

        /// <summary>The day the profile was sent to the client (Client Submitted, or after internal Round 1 / Round 2).</summary>
        public DateOnly? SubmittedToClientOn { get; set; }

        public List<InterviewDto> Interviews { get; set; } = [];
    }

    /// <summary>One interview round of an application.</summary>
    public class InterviewDto
    {
        /// <summary>Id of the interview, so the screens can open its details page.</summary>
        public int InterviewId { get; set; }

        public int StageId { get; set; }
        public string RoundName { get; set; } = string.Empty;

        /// <summary>India local date and time, e.g. "2026-12-10T11:00:00".</summary>
        public DateTime ScheduledAt { get; set; }

        public string? Feedback { get; set; }

        /// <summary>Scheduled, Completed, Cancelled or NoShow.</summary>
        public string Status { get; set; } = string.Empty;

        /// <summary>Panel result once Completed: Strongly Recommend, Recommend or Not Recommend (older: Selected, Further round, On hold, Rejected).</summary>
        public string? Outcome { get; set; }
    }

    /// <summary>A pipeline stage for the dropdown.</summary>
    public class PipelineStageDto
    {
        public int StageId { get; set; }
        public string Name { get; set; } = string.Empty;
        public bool IsInterviewRound { get; set; }
        /// <summary>Pipeline step. Paired stages (e.g. Round 1 and Client Round 1) share it; only one of a pair is used.</summary>
        public int SortOrder { get; set; }
    }
}
