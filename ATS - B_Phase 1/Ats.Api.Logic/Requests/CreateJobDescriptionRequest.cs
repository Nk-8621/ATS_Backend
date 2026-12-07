namespace Ats.Api.Logic.Requests
{
    /// <summary>
    /// POST /api/job-descriptions - "Add new" on the Job Descriptions page.
    /// Creates the requisition (REQ-10x with this role name) and its JD in one save.
    /// </summary>
    public class CreateJobDescriptionRequest : SaveJobDescriptionRequest
    {
        /// <summary>Role name, shown as "REQ-10x &lt;Role name&gt;" (stored as the requisition title).</summary>
        public string? Title { get; set; }

        public string? Location { get; set; }

        public int? Openings { get; set; }

        /// <summary>Required for the HR Manager; recruiters own what they create.</summary>
        public int? RecruiterUserId { get; set; }
    }
}
