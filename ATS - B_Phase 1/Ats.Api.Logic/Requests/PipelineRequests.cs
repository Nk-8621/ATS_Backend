namespace Ats.Api.Logic.Requests
{
    /// <summary>PATCH /api/pipeline/stage - set the stage of one or more candidates ("Apply to selected").</summary>
    public class UpdatePipelineStageRequest
    {
        public List<int>? ApplicationIds { get; set; }
        public int? StageId { get; set; }

        /// <summary>Required when moving to Client Submitted: the client the profile is sent to.</summary>
        public string? ClientName { get; set; }
    }

    /// <summary>PUT /api/pipeline/{applicationId}/interviews/{stageId} - date/time and feedback of a round.</summary>
    public class SaveInterviewRequest
    {
        /// <summary>India local date and time, e.g. "2026-12-10T11:00".</summary>
        public DateTime? ScheduledAt { get; set; }

        public string? Feedback { get; set; }
    }
}
