namespace Ats.Api.Logic.DTO
{
    /// <summary>One row of GET /api/job-descriptions: a requisition the user can see, with its JD status.</summary>
    public class JdListItemDto
    {
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string RecruiterName { get; set; } = string.Empty;
        public string HireType { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public int Openings { get; set; }
        public bool HasJd { get; set; }
        public string? JdFileName { get; set; }

        /// <summary>Location and status of the requisition (shown with the JD).</summary>
        public string Location { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;

        /// <summary>How many of the six JD fields are filled (experience, qualification, budget, notice period, key skills, responsibilities).</summary>
        public int FilledFields { get; set; }
    }
}
