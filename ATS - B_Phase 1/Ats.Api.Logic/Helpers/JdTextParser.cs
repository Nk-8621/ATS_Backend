using System.Text.RegularExpressions;
using Ats.Api.Logic.DTO;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>
    /// Reads Key skills and Roles &amp; responsibilities from the text of a JD file (HR, 23 Dec), by their section headings:
    /// "Key Skills", "Skills", "Technical Skills", "Required Skills", "Skill Set" … and "Roles and Responsibilities",
    /// "Responsibilities", "Key Responsibilities", "Job Responsibilities", "Duties" … A section runs until the next
    /// heading. Nothing is guessed: a section that is not found is left empty for the recruiter to type.
    /// </summary>
    public static partial class JdTextParser
    {
        private const int KeySkillsMax = 1000;
        private const int ResponsibilitiesMax = 4000;

        private static readonly string[] SkillHeadings =
        [
            "key skills required", "key skills", "skills required", "skill set", "skillset", "technical skills", "required skills",
            "mandatory skills", "primary skills", "must have skills", "must have", "core skills", "desired skills", "skills"
        ];
        private static readonly string[] ResponsibilityHeadings =
        [
            "roles and responsibilities", "roles & responsibilities", "role and responsibilities", "role & responsibilities",
            "duties and responsibilities", "duties & responsibilities", "key responsibilities", "job responsibilities",
            "role responsibilities", "responsibilities", "what you will do", "what you'll do", "duties"
        ];
        /// <summary>Other headings that end a section (only when they stand alone on their line).</summary>
        private static readonly string[] OtherHeadings =
        [
            "qualification", "qualifications", "education", "educational qualification", "experience", "experience required",
            "requirements", "eligibility", "about us", "about the company", "about the role", "company overview", "benefits",
            "perks", "location", "job location", "salary", "ctc", "compensation", "budget", "notice period", "job title",
            "designation", "role", "job summary", "summary", "overview", "nice to have", "good to have", "preferred skills",
            "how to apply", "contact", "employment type", "work mode", "shift", "openings", "number of positions"
        ];

        public static JdExtractDto Parse(string text)
        {
            var lines = (text ?? string.Empty).Replace("\r", string.Empty).Split('\n').Select(l => l.Trim()).ToList();
            var dto = new JdExtractDto { HasText = lines.Any(l => l.Length > 0) };

            var skills = Section(lines, SkillHeadings);
            if (skills.Count > 0)
            {
                var items = skills
                    .SelectMany(l => SkillSplit().Split(StripBullet(l)))
                    .Select(s => s.Trim().TrimEnd('.', ':').Trim())
                    .Where(s => s.Length is > 0 and <= 100 && s.Any(char.IsLetter))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();
                var joined = Fit(items, ", ", KeySkillsMax);
                if (joined.Length > 0) { dto.KeySkills = joined; dto.FoundFields.Add("keySkills"); }
            }

            var duties = Section(lines, ResponsibilityHeadings);
            if (duties.Count > 0)
            {
                var items = duties.Select(StripBullet).Where(l => l.Length > 0 && l.Any(char.IsLetter)).ToList();
                var joined = Fit(items, "\n", ResponsibilitiesMax);
                if (joined.Length > 0) { dto.Responsibilities = joined; dto.FoundFields.Add("responsibilities"); }
            }
            return dto;
        }

        /// <summary>The lines under the first heading found from this list (text on the heading line after a colon counts too).</summary>
        private static List<string> Section(List<string> lines, string[] headings)
        {
            for (var i = 0; i < lines.Count; i++)
            {
                if (!IsHeading(lines[i], headings, out var rest)) continue;
                var body = new List<string>();
                if (rest.Length > 0) body.Add(rest);
                for (var j = i + 1; j < lines.Count; j++)
                {
                    var line = lines[j];
                    if (IsAnyHeading(line)) break;
                    if (line.Length > 0) body.Add(line);
                }
                if (body.Count > 0) return body;
            }
            return [];
        }

        private static bool IsAnyHeading(string line) =>
            IsHeading(line, SkillHeadings, out _)
            || IsHeading(line, ResponsibilityHeadings, out _)
            || (IsHeading(line, OtherHeadings, out var rest) && rest.Length == 0);

        /// <summary>"Key Skills", "KEY SKILLS:", "Key Skills - C#, SQL" (rest = "C#, SQL"). Not a sentence that merely starts with the word.</summary>
        private static bool IsHeading(string line, string[] headings, out string rest)
        {
            rest = string.Empty;
            var clean = StripBullet(line);
            if (clean.Length == 0 || clean.Length > 120) return false;
            var lower = clean.ToLowerInvariant();
            foreach (var h in headings)
            {
                if (!lower.StartsWith(h, StringComparison.Ordinal)) continue;
                var trimmed = clean[h.Length..].TrimStart();
                if (trimmed.Length == 0) return true;                       // the heading alone
                if (trimmed[0] is ':' or '-' or '–' or '|')                 // heading followed by its content
                {
                    rest = trimmed[1..].Trim();
                    return true;
                }
                // e.g. "experience" in "experience required": try the longer headings too
            }
            return false;
        }

        private static string StripBullet(string line) => BulletPrefix().Replace(line, string.Empty).Trim();

        private static string Fit(List<string> items, string separator, int max)
        {
            var result = string.Empty;
            foreach (var item in items)
            {
                var next = result.Length == 0 ? item : result + separator + item;
                if (next.Length > max) break;
                result = next;
            }
            return result;
        }

        /// <summary>Bullets and numbering at the start of a line: •, -, *, ▪, ●, ◦, ✓, 1., 1), a., (i) …</summary>
        [GeneratedRegex(@"^\s*(?:[•\-\*▪●◦·✓✔➢►‣]\s*|\(?\d{1,2}[\.\)]\s+|\(?[a-h][\.\)]\s+|\([ivx]+\)\s+)", RegexOptions.IgnoreCase)]
        private static partial Regex BulletPrefix();

        /// <summary>Skills are split on commas, semicolons, pipes and spaced slashes ("C#/.NET" stays whole).</summary>
        [GeneratedRegex(@"\s*[,;|]\s*|\s+/\s+")]
        private static partial Regex SkillSplit();
    }
}
