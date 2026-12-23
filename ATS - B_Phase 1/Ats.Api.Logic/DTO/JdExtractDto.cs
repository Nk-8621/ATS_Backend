namespace Ats.Api.Logic.DTO
{
    /// <summary>POST /api/job-descriptions/extract: Key skills and Roles &amp; responsibilities read from a JD file (nothing saved).</summary>
    public class JdExtractDto
    {
        /// <summary>Comma separated, as the JD form expects; null when not found.</summary>
        public string? KeySkills { get; set; }
        /// <summary>One responsibility per line; null when not found.</summary>
        public string? Responsibilities { get; set; }
        /// <summary>"keySkills", "responsibilities": the fields that were found.</summary>
        public List<string> FoundFields { get; set; } = [];
        /// <summary>False for a scanned PDF (no text to read).</summary>
        public bool HasText { get; set; }
    }
}
