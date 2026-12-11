namespace Ats.Api.Logic.DTO
{
    /// <summary>Counts shown next to the left-menu items (the user's own work; the HR Manager sees all).</summary>
    public class NavCountsDto
    {
        /// <summary>Requisitions that are Open or On hold.</summary>
        public int Requisitions { get; set; }

        /// <summary>Profiles waiting for a screening decision.</summary>
        public int Screening { get; set; }

        /// <summary>Shortlisted candidates still moving through the interview stages (not Joined or Rejected).</summary>
        public int Pipeline { get; set; }

        /// <summary>Scheduled interviews that have ended and are waiting for feedback.</summary>
        public int PendingFeedback { get; set; }

        /// <summary>Selected or Offered candidates, and joiners not yet entered in KEKA.</summary>
        public int Onboarding { get; set; }

        /// <summary>Open or On-hold requisitions without a job description.</summary>
        public int MissingJd { get; set; }
    }
}
