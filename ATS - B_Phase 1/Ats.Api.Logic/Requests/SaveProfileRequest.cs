namespace Ats.Api.Logic.Requests
{
    /// <summary>
    /// POST /api/requisitions/{requisitionId}/profiles (add) and
    /// PUT  /api/requisitions/{requisitionId}/profiles/{candidateId} (edit).
    /// </summary>
    public class SaveProfileRequest
    {
        public string? FullName { get; set; }

        /// <summary>10-digit Indian mobile. Spaces, dashes and a +91/0 prefix are accepted and removed.</summary>
        public string? Mobile { get; set; }

        public string? Email { get; set; }

        /// <summary>Years, 0 to 60, one decimal (e.g. 4.5).</summary>
        public decimal? ExperienceYrs { get; set; }

        public string? Location { get; set; }
        public string? Qualification { get; set; }

        /// <summary>Current CTC in lakhs per annum. Required when experience is more than 0.</summary>
        public decimal? CtcLpa { get; set; }

        /// <summary>CandidateSources id. Defaults to 1 (Manual upload).</summary>
        public int? SourceId { get; set; }
        public string? CurrentCompany { get; set; }
        public decimal? ExpectedCtcLpa { get; set; }
        public string? NoticePeriod { get; set; }
    }
}
