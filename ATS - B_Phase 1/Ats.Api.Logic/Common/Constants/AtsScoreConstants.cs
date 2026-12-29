namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>AtsScoreRequests.Status values (CK_AtsScore_Status).</summary>
    public static class AtsScoreStatuses
    {
        public const string Pending = "Pending";
        public const string Processing = "Processing";
        public const string Done = "Done";
        public const string Failed = "Failed";
    }

    public static class AtsScoreLimits
    {
        /// <summary>Most candidates in one "Generate for selected".</summary>
        public const int MaxGenerate = 200;
        public const int DefaultTake = 20;
        public const int MaxTake = 50;
        public const int MatchedSkillsJson = 2000;
        public const int SkillLength = 100;
        public const int FailReason = 500;
    }

    public static class DsScoringLimits
    {
        /// <summary>Most candidates in one batch to the DS app (its own limit is 50).</summary>
        public const int MaxBatch = 50;
    }
}
