namespace Ats.Api.Logic.Helpers
{
    /// <summary>
    /// "Today" for business dates (requisition start/end), in India time, so a requisition created at
    /// 1 AM IST gets today's date and not yesterday's (UTC).
    /// </summary>
    public static class AppClock
    {
        private static readonly TimeZoneInfo India = FindIndiaTimeZone();

        public static DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, India));

        /// <summary>Current India time (interview times are stored as India local time).</summary>
        public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, India);

        /// <summary>A stored UTC time (database default SYSUTCDATETIME or DateTime.UtcNow) as India time.</summary>
        public static DateTime FromUtc(DateTime utc) => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), India);

        private static TimeZoneInfo FindIndiaTimeZone()
        {
            foreach (var id in new[] { "India Standard Time", "Asia/Kolkata" })
            {
                if (TimeZoneInfo.TryFindSystemTimeZoneById(id, out var zone))
                {
                    return zone;
                }
            }
            return TimeZoneInfo.CreateCustomTimeZone("IST", TimeSpan.FromMinutes(330), "India Standard Time", "India Standard Time");
        }
    }
}
