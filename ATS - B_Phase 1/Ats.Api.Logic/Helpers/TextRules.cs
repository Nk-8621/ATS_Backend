using System.Text.RegularExpressions;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>What a free-text field holds; decides which content rule applies (same rules as the frontend textRules.ts).</summary>
    public enum TextKind
    {
        /// <summary>Role name, client name, qualification, company, skills, responsibilities: must contain a letter.</summary>
        Text,
        /// <summary>Location: letters, spaces, commas, dots and hyphens only.</summary>
        Location,
        /// <summary>Experience required, e.g. "3-5 years": must contain a number.</summary>
        Experience,
        /// <summary>Budget, e.g. "10-14 LPA": must contain a number.</summary>
        Budget,
        /// <summary>Notice period, e.g. "30 days" or "Immediate": must contain a letter or a number.</summary>
        Notice,
    }

    /// <summary>Content rules for free-text fields (agreed 22 Dec): no symbol-only text, and no &lt; or &gt;.</summary>
    public static partial class TextRules
    {
        private static readonly char[] AngleBrackets = { '<', '>' };

        public const string AngleMessage = "The characters < and > are not allowed.";
        public const string TextMessage = "Use words, not only numbers or symbols.";
        public const string LocationMessage = "Use letters only (spaces, commas, dots and hyphens are allowed).";
        public const string ExperienceMessage = "Include a number, for example 3-5 years.";
        public const string BudgetMessage = "Include a number, for example 10-14 LPA.";
        public const string NoticeMessage = "Enter the notice period, for example 30 days or Immediate.";

        /// <summary>Returns the error message for the value, or null when it is fine. Empty values are left to the required checks.</summary>
        public static string? Problem(string? value, TextKind kind)
        {
            var v = value?.Trim();
            if (string.IsNullOrEmpty(v)) return null;
            if (v.IndexOfAny(AngleBrackets) >= 0) return AngleMessage;

            var hasLetter = v.Any(char.IsLetter);
            var hasDigit = v.Any(char.IsDigit);
            return kind switch
            {
                TextKind.Location => hasLetter && LocationPattern().IsMatch(v) ? null : LocationMessage,
                TextKind.Experience => hasDigit ? null : ExperienceMessage,
                TextKind.Budget => hasDigit ? null : BudgetMessage,
                TextKind.Notice => hasLetter || hasDigit ? null : NoticeMessage,
                _ => hasLetter ? null : TextMessage,
            };
        }

        [GeneratedRegex(@"^[\p{L}\p{M} ,.\-]+$")]
        private static partial Regex LocationPattern();
    }
}
