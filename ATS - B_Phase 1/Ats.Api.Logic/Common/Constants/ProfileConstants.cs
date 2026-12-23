namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>Same limits as the Candidates table and the frontend (shared/validators/profileValidation.ts).</summary>
    public static class ProfileLimits
    {
        public const int FullName = 100;
        public const int Email = 254;
        public const int Location = 100;
        public const int Qualification = 100;
        public const decimal ExperienceMax = 60m;
        public const decimal CtcMax = 9999.99m;
        public const int Company = 150;
        public const int NoticePeriod = 30;
        public const int Skills = 300;
        public const int YearOfPassingMin = 1970;
        /// <summary>The notice period value that asks for the last working day.</summary>
        public const string InNoticePeriod = "In notice period";
        /// <summary>The last working day may be at most this many days ahead.</summary>
        public const int LastWorkingDayMaxDays = 180;
    }

    /// <summary>Default status ids for a new profile (CallStatuses / ScreeningStatuses in 02_reference_data.sql).</summary>
    public static class ApplicationDefaults
    {
        public const byte CallStatusNotCalled = 1;
        public const byte ScreeningPending = 1;
        public const byte SourceManualUpload = 1;
    }
}
