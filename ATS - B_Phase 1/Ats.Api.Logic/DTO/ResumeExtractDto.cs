namespace Ats.Api.Logic.DTO
{
    /// <summary>
    /// Details read from a resume for the Add candidate form. Every field is a suggestion: null when not found.
    /// The recruiter checks and edits them before saving; nothing is stored by the extraction itself.
    /// </summary>
    public class ResumeExtractDto
    {
        public string? FullName { get; set; }
        public string? Mobile { get; set; }
        public string? Email { get; set; }
        public decimal? ExperienceYrs { get; set; }
        public decimal? CtcLpa { get; set; }
        public decimal? ExpectedCtcLpa { get; set; }
        public string? NoticePeriod { get; set; }
        public string? CurrentCompany { get; set; }
        public string? Location { get; set; }
        public string? Qualification { get; set; }

        /// <summary>Skills from the resume's skills section (comma separated); suggested as primary skills.</summary>
        public string? Skills { get; set; }

        /// <summary>Year next to the highest qualification.</summary>
        public int? YearOfPassing { get; set; }

        /// <summary>Names of the fields that were found (camelCase, as in the profile form).</summary>
        public List<string> FoundFields { get; set; } = new();

        /// <summary>False when the file had no readable text (for example a scanned PDF).</summary>
        public bool HasText { get; set; }
    }
}
