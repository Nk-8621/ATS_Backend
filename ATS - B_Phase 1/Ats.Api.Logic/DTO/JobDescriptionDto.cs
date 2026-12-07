namespace Ats.Api.Logic.DTO
{
    /// <summary>GET /api/requisitions/{requisitionId}/job-description. JD fields are null when no JD exists yet.</summary>
    public class JobDescriptionDto
    {
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string HireType { get; set; } = string.Empty;
        public string? ClientName { get; set; }
        public string? ExperienceRequired { get; set; }
        public string? Qualification { get; set; }
        public string? BudgetRange { get; set; }
        public string? NoticePeriod { get; set; }
        public string? KeySkills { get; set; }
        public string? Responsibilities { get; set; }
        public JdFileDto? JdFile { get; set; }
    }
}
