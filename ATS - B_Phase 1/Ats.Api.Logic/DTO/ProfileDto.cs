namespace Ats.Api.Logic.DTO
{
    /// <summary>One candidate profile on a requisition (Requisitions → Profiles).</summary>
    public class ProfileDto
    {
        public int ApplicationId { get; set; }
        public int CandidateId { get; set; }
        public int RequisitionId { get; set; }
        public string FullName { get; set; } = string.Empty;
        public string Mobile { get; set; } = string.Empty;
        public string Email { get; set; } = string.Empty;
        public decimal ExperienceYrs { get; set; }
        public string? Location { get; set; }
        public string? Qualification { get; set; }
        public decimal? CtcLpa { get; set; }
        public string? CurrentCompany { get; set; }
        public decimal? ExpectedCtcLpa { get; set; }
        public string? NoticePeriod { get; set; }
        /// <summary>Only with the notice period "In notice period".</summary>
        public DateOnly? LastWorkingDay { get; set; }
        public decimal? RelevantExperienceYrs { get; set; }
        public string? PrimarySkills { get; set; }
        public string? SecondarySkills { get; set; }
        public string? PreferredLocation { get; set; }
        public string? AlternateMobile { get; set; }
        public int? YearOfPassing { get; set; }
        public int SourceId { get; set; }
        public string SourceName { get; set; } = string.Empty;
        public DocumentDto? Resume { get; set; }
        public DocumentDto? Pan { get; set; }

        /// <summary>Latest ATS score state; null if never requested.</summary>
        public AtsScoreDto? AtsScore { get; set; }
        public DateTime CreatedOn { get; set; }

        /// <summary>Only on "add": the person was already saved (same mobile or email), so their saved profile was added to this requisition.</summary>
        public bool ExistingProfile { get; set; }

        /// <summary>Only on "add" of an existing profile: the other requisitions the candidate is on.</summary>
        public List<string>? OtherRequisitions { get; set; }
    }
}
