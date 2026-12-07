namespace Ats.Api.Logic.Requests
{
    /// <summary>PUT /api/requisitions/{requisitionId}/job-description - creates or updates the JD.</summary>
    public class SaveJobDescriptionRequest
    {
        /// <summary>Internal or Client. Stored on the requisition.</summary>
        public string? HireType { get; set; }

        /// <summary>Required for a Client hire; cleared for Internal.</summary>
        public string? ClientName { get; set; }

        public string? ExperienceRequired { get; set; }
        public string? Qualification { get; set; }
        public string? BudgetRange { get; set; }
        public string? NoticePeriod { get; set; }
        public string? KeySkills { get; set; }
        public string? Responsibilities { get; set; }
    }
}
