namespace Ats.Api.Logic.Options
{
    /// <summary>Settings for the Data Science scoring app (appsettings section "AtsScoring").</summary>
    public class AtsScoringOptions
    {
        public const string SectionName = "AtsScoring";

        /// <summary>
        /// Secret the scoring app sends in the X-Api-Key header. Empty = the scoring endpoints are switched off.
        /// Keep the real value out of Git (appsettings.Development.json locally, server settings later).
        /// </summary>
        public string ApiKey { get; set; } = string.Empty;

        /// <summary>A request picked up but not answered within this many minutes is offered again.</summary>
        public int StuckAfterMinutes { get; set; } = 15;
    }
}
