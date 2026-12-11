namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>KPI codes (same CHECK as dbo.KpiTargets, same KPIs as the approved prototype). Actuals are per calendar month.</summary>
    public static class KpiCodes
    {
        public const string Calls = "CALLS";
        public const string ConnectRate = "CONNECT_RATE";
        public const string Shortlisted = "SHORTLISTED";
        public const string Scheduled = "SCHEDULED";
        public const string Selected = "SELECTED";
        public const string Onboarded = "ONBOARDED";

        public static readonly IReadOnlyList<(string Code, string Name)> All =
        [
            (Calls, "Calls made"),
            (ConnectRate, "Connect rate (%)"),
            (Shortlisted, "Shortlisted"),
            (Scheduled, "Interviews scheduled"),
            (Selected, "Selected"),
            (Onboarded, "Joined")
        ];

        public const decimal MaxTarget = 9999m;
    }

    /// <summary>Kinds of events in a candidate's track.</summary>
    public static class TrackKinds
    {
        public const string Profile = "profile";
        public const string Call = "call";
        public const string Screening = "screening";
        public const string Stage = "stage";
        public const string Interview = "interview";
        public const string Ats = "ats";
        public const string Keka = "keka";
    }

    public static class ReportLimits
    {
        public const int MaxRangeDays = 366;
        public const int UpcomingInterviews = 6;
    }
}
