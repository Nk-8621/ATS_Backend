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

        /// <summary>"Internal" or "Client".</summary>
        public string HireType { get; set; } = string.Empty;

        /// <summary>Client name for client hires; null for internal hires.</summary>
        public string? ClientName { get; set; }

        /// <summary>Whether the requisition has a job description.</summary>
        public bool HasJd { get; set; }

        /// <summary>Active candidate profiles on the requisition.</summary>
        public int Profiles { get; set; }

        /// <summary>Candidates at Interview Scheduled, Round 1, Round 2 or HR Round.</summary>
        public int InInterview { get; set; }

        /// <summary>Candidates at Selected, Offered or Joined.</summary>
        public int Offers { get; set; }

        /// <summary>Candidates who have joined (openings filled).</summary>
        public int Filled { get; set; }
    }
}
