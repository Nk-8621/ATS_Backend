namespace Ats.Api.Logic.Options
{
    /// <summary>
    /// One-click scoring by the Data Science app (appsettings section "DsScoring").
    /// When Enabled, "Generate" sends the candidates straight to the DS app (POST /api/internal/ats/score-batch);
    /// the DS app reads the files from FileStorage:RootPath, scores without HR steps and answers on
    /// /api/ats-scoring/{requestId}/result or /failed (AtsScoring:ApiKey). Off = the old pick-up flow (/api/ats-scoring/pending).
    /// </summary>
    public class DsScoringOptions
    {
        public const string SectionName = "DsScoring";

        public bool Enabled { get; set; }

        /// <summary>The DS app address, e.g. http://127.0.0.1:8152 (same machine).</summary>
        public string BaseUrl { get; set; } = "http://127.0.0.1:8152";

        /// <summary>Sent as X-ATS-Service-Key; equals ATS_INTERNAL_API_KEY in the DS app (32+ characters). Keep out of Git.</summary>
        public string ServiceKey { get; set; } = string.Empty;

        /// <summary>The DS app only accepts the batch and answers at once; this is not the scoring time.</summary>
        public int TimeoutSeconds { get; set; } = 15;

        public bool IsConfigured => ServiceKey.Length >= 32 && Uri.TryCreate(BaseUrl, UriKind.Absolute, out _);
    }
}
