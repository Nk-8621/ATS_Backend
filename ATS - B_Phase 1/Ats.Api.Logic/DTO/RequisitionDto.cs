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

        /// <summary>The day the requisition was created, e.g. "2026-12-07".</summary>
        public DateOnly StartDate { get; set; }

        /// <summary>The day it was Closed; null while Open / On hold.</summary>
        public DateOnly? EndDate { get; set; }
    }
}
