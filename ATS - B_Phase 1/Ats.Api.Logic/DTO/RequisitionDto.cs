namespace Ats.Api.Logic.DTO
{
    /// <summary>One row of the Requisitions list.</summary>
    public class RequisitionDto
    {
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public string Location { get; set; } = string.Empty;
        public int Openings { get; set; }
        public string Status { get; set; } = string.Empty;
        public int RecruiterUserId { get; set; }
        public string RecruiterName { get; set; } = string.Empty;
        public DateTime CreatedOn { get; set; }
    }
}
