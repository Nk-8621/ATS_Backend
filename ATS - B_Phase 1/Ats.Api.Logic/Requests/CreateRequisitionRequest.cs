namespace Ats.Api.Logic.Requests
{
    /// <summary>POST /api/requisitions. RecruiterUserId is required for the HR Manager; recruiters own what they create.</summary>
    public class CreateRequisitionRequest
    {
        public string? Title { get; set; }
        public string? Location { get; set; }
        public int? Openings { get; set; }
        public int? RecruiterUserId { get; set; }
    }
}
