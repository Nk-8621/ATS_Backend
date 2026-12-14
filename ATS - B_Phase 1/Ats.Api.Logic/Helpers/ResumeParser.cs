using System.Globalization;
using System.Text.RegularExpressions;
using Ats.Api.Logic.DTO;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>
    /// Reads candidate details from resume text with simple, predictable rules (no AI): email, Indian mobile,
    /// name (first name-like line at the top), total experience, CTC, notice period, current company, location,
    /// highest qualification and the skills line. Anything not found is left empty for the recruiter.
    /// </summary>
    public static class ResumeParser
    {
        private static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(200);
        private static readonly RegexOptions Opt = RegexOptions.IgnoreCase | RegexOptions.CultureInvariant;

        private static readonly Regex EmailRx = new(@"[A-Z0-9._%+\-]+@[A-Z0-9.\-]+\.[A-Z]{2,}", Opt, Timeout);
        private static readonly Regex MobileRx = new(@"(?<!\d)(?:\+?91[\s\-]?|0)?([6-9]\d{2}[\s\-]?\d{3}[\s\-]?\d{4}|[6-9]\d{4}[\s\-]?\d{5})(?!\d)", Opt, Timeout);
        private static readonly Regex ExpRx = new(@"(\d{1,2}(?:\.\d{1,2})?)\s*\+?\s*(?:years?|yrs?)(?:\s*(?:and\s*)?\d{1,2}\s*(?:months?|mos?))?\s*(?:of\s+)?(?:total\s+|overall\s+|professional\s+|IT\s+|industry\s+|relevant\s+|work\s+)*(?:experience|exp\b)", Opt, Timeout);
        private static readonly Regex ExpLabelRx = new(@"(?:total|overall)?\s*experience\s*[:\-–]\s*(\d{1,2}(?:\.\d{1,2})?)\s*\+?\s*(?:years?|yrs?)", Opt, Timeout);
        private static readonly Regex CtcRx = new(@"(?:current|present)\s*(?:ctc|salary|package)\s*[:\-–]?\s*(?:rs\.?|inr|₹)?\s*(\d{1,3}(?:\.\d{1,2})?)\s*(?:lpa|lakhs?|lacs?|l\b)", Opt, Timeout);
        private static readonly Regex ECtcRx = new(@"expected\s*(?:ctc|salary|package)\s*[:\-–]?\s*(?:rs\.?|inr|₹)?\s*(\d{1,3}(?:\.\d{1,2})?)\s*(?:lpa|lakhs?|lacs?|l\b)", Opt, Timeout);
        private static readonly Regex NoticeRx = new(@"notice\s*period\s*[:\-–]?\s*(immediate(?:ly)?|serving[^\n,;]{0,20}|\d{1,3}\s*(?:days?|months?|weeks?))", Opt, Timeout);
        private static readonly Regex CompanyLabelRx = new(@"(?:current\s*(?:company|employer|organi[sz]ation)|present\s*(?:company|employer))\s*[:\-–]\s*([^\n|,;]{2,60})", Opt, Timeout);
        private static readonly Regex CompanyWorkingRx = new(@"(?:currently|presently)\s+(?:working|employed)\s+(?:as\s+[^\n]{2,40}?\s+)?(?:at|with|in|for)\s+([A-Z][^\n.,;|()]{1,60})", Opt, Timeout);
        private static readonly Regex PresentLineRx = new(@"\b(?:present|till\s*date|to\s*date|current|now)\b", Opt, Timeout);
        private static readonly Regex CompanySuffixRx = new(@"([A-Z][A-Za-z0-9&.\- ]{1,50}?(?:\s(?:Pvt\.?|Private|Ltd\.?|Limited|Technologies|Technology|Solutions|Services|Systems|Software|Consulting|Consultancy|Infotech|Labs|Inc\.?|LLP|Corporation|Corp\.?|Group))+)(?=$|[\s|,;()\-–])", RegexOptions.CultureInvariant, Timeout);
        private static readonly Regex LocationLabelRx = new(@"(?:current\s*location|location|city|based\s*(?:in|at)|address)\s*[:\-–]\s*([A-Za-z][A-Za-z .]{1,40})", Opt, Timeout);
        private static readonly Regex SkillsRx = new(@"(?:key\s*skills|technical\s*skills|skills|core\s*competencies|technologies)\s*[:\-–]\s*([^\n]{3,300})", Opt, Timeout);

        private static readonly string[] Cities =
        [
            "Hyderabad", "Secunderabad", "Bengaluru", "Bangalore", "Chennai", "Pune", "Mumbai", "Navi Mumbai", "Thane", "Delhi", "New Delhi",
            "Noida", "Gurugram", "Gurgaon", "Kolkata", "Ahmedabad", "Kochi", "Cochin", "Coimbatore", "Indore", "Jaipur", "Nagpur",
            "Visakhapatnam", "Vizag", "Vijayawada", "Mysuru", "Mysore", "Chandigarh", "Lucknow", "Bhubaneswar", "Trivandrum",
            "Thiruvananthapuram", "Mangaluru", "Mangalore", "Warangal", "Guntur", "Madurai", "Surat", "Vadodara", "Bhopal", "Patna"
        ];

        // Highest first: the first match in this list wins.
        private static readonly (string Label, Regex Rx)[] Qualifications =
        [
            ("PhD", new(@"\bph\.?\s?d\b", Opt, Timeout)),
            ("M.Tech", new(@"\bm\.?\s?tech\b", Opt, Timeout)),
            ("M.E.", new(@"\bm\.\s?e\.?(?=\s|,|$)|\bmaster of engineering\b", Opt, Timeout)),
            ("MBA", new(@"\bmba\b|\bpgdm\b", Opt, Timeout)),
            ("MCA", new(@"\bmca\b|master of computer applications", Opt, Timeout)),
            ("M.Sc", new(@"\bm\.?\s?sc\b", Opt, Timeout)),
            ("M.Com", new(@"\bm\.?\s?com\b", Opt, Timeout)),
            ("B.Tech", new(@"\bb\.?\s?tech\b|bachelor of technology", Opt, Timeout)),
            ("B.E.", new(@"\bb\.\s?e\.?(?=\s|,|$)|\bbachelor of engineering\b", Opt, Timeout)),
            ("BCA", new(@"\bbca\b", Opt, Timeout)),
            ("B.Sc", new(@"\bb\.?\s?sc\b", Opt, Timeout)),
            ("B.Com", new(@"\bb\.?\s?com\b", Opt, Timeout)),
            ("BBA", new(@"\bbba\b", Opt, Timeout)),
            ("Diploma", new(@"\bdiploma\b", Opt, Timeout)),
        ];

        private static readonly string[] NotNameWords =
        [
            "resume", "curriculum", "vitae", "cv", "profile", "email", "e-mail", "phone", "mobile", "contact", "address", "summary",
            "objective", "experience", "skills", "education", "linkedin", "github", "www", "http", "career", "personal", "details"
        ];

        public static ResumeExtractDto Parse(string text)
        {
            var dto = new ResumeExtractDto();
            text = (text ?? string.Empty).Replace(' ', ' ').Replace("\r", string.Empty);
            dto.HasText = text.Count(char.IsLetter) >= 30;
            if (!dto.HasText) return dto;

            var lines = text.Split('\n').Select(l => Regex.Replace(l, @"\s+", " ").Trim()).Where(l => l.Length > 0).ToList();

            dto.Email = Safe(() => EmailRx.Match(text) is { Success: true } m ? m.Value.ToLowerInvariant() : null);
            dto.Mobile = Safe(() => MobileRx.Match(text) is { Success: true } m ? Regex.Replace(m.Groups[1].Value, @"\D", string.Empty) : null);
            dto.FullName = Safe(() => FindName(lines, dto.Email));
            dto.ExperienceYrs = Safe(() => FindExperience(text));
            dto.CtcLpa = Safe(() => Number(CtcRx.Match(text)));
            dto.ExpectedCtcLpa = Safe(() => Number(ECtcRx.Match(text)));
            dto.NoticePeriod = Safe(() => FindNotice(text));
            dto.CurrentCompany = Safe(() => FindCompany(text, lines));
            dto.Location = Safe(() => FindLocation(text, lines));
            dto.Qualification = Safe(() => Qualifications.FirstOrDefault(q => q.Rx.IsMatch(text)).Label);
            dto.YearOfPassing = Safe(() => FindYearOfPassing(lines, dto.Qualification));
            dto.Skills = Safe(() => SkillsRx.Match(text) is { Success: true } m ? Clip(m.Groups[1].Value.Trim().TrimEnd('.', ','), 300) : null);

            void Found(string name, object? v) { if (v is not null) dto.FoundFields.Add(name); }
            Found("fullName", dto.FullName);
            Found("mobile", dto.Mobile);
            Found("email", dto.Email);
            Found("experienceYrs", dto.ExperienceYrs);
            Found("ctcLpa", dto.CtcLpa);
            Found("expectedCtcLpa", dto.ExpectedCtcLpa);
            Found("noticePeriod", dto.NoticePeriod);
            Found("currentCompany", dto.CurrentCompany);
            Found("location", dto.Location);
            Found("qualification", dto.Qualification);
            Found("primarySkills", dto.Skills);
            Found("yearOfPassing", dto.YearOfPassing);
            return dto;
        }

        private static string? FindName(List<string> lines, string? email)
        {
            foreach (var raw in lines.Take(8))
            {
                var line = Regex.Replace(raw, @"^(name|candidate name)\s*[:\-–]\s*", string.Empty, Opt);
                line = line.Split(['|', '•', ','])[0].Trim();
                if (line.Length < 3 || line.Length > 40) continue;
                if (line.Any(char.IsDigit) || line.Contains('@')) continue;
                var words = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (words.Length is < 2 or > 4) continue;
                if (!words.All(w => Regex.IsMatch(w, @"^[A-Za-z][A-Za-z.'\-]*$"))) continue;
                if (words.Any(w => NotNameWords.Contains(w.Trim('.').ToLowerInvariant()))) continue;
                return TitleCase(line);
            }
            // Fall back to the part of the email before @ when it looks like first.last
            if (email is not null && Regex.Match(email, @"^([a-z]{2,})[._]([a-z]{2,})@") is { Success: true } m)
            {
                return TitleCase($"{m.Groups[1].Value} {m.Groups[2].Value}");
            }
            return null;
        }

        /// <summary>The (latest) year on the line of the highest qualification, or on the line after it.</summary>
        private static int? FindYearOfPassing(List<string> lines, string? qualification)
        {
            if (qualification is null) return null;
            var rx = Qualifications.First(q => q.Label == qualification).Rx;
            for (var i = 0; i < lines.Count; i++)
            {
                if (!rx.IsMatch(lines[i])) continue;
                foreach (var line in new[] { lines[i], i + 1 < lines.Count ? lines[i + 1] : string.Empty })
                {
                    var years = Regex.Matches(line, @"\b(19[7-9]\d|20\d{2})\b", RegexOptions.None, Timeout)
                        .Select(m => int.Parse(m.Value)).Where(y => y <= DateTime.UtcNow.Year + 1).ToList();
                    if (years.Count > 0) return years.Max();
                }
            }
            return null;
        }

        private static decimal? FindExperience(string text)
        {
            var m = ExpLabelRx.Match(text);
            if (!m.Success) m = ExpRx.Match(text);
            if (!m.Success) return null;
            var v = decimal.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
            var months = Regex.Match(m.Value, @"(\d{1,2})\s*(?:months?|mos?)", Opt);
            if (months.Success && !m.Groups[1].Value.Contains('.')) v += Math.Round(int.Parse(months.Groups[1].Value) / 12m, 1);
            return v is >= 0 and <= 50 ? v : null;
        }

        private static string? FindNotice(string text)
        {
            var m = NoticeRx.Match(text);
            if (!m.Success) return null;
            var v = m.Groups[1].Value.Trim().ToLowerInvariant();
            if (v.StartsWith("immediate") || v.StartsWith("serving")) return "Immediate";
            var n = int.Parse(Regex.Match(v, @"\d+").Value);
            var days = v.Contains("month") ? n * 30 : v.Contains("week") ? n * 7 : n;
            return days == 0 ? "Immediate" : $"{days} days";
        }

        private static string? FindCompany(string text, List<string> lines)
        {
            if (CompanyLabelRx.Match(text) is { Success: true } a) return Clean(a.Groups[1].Value);
            if (CompanyWorkingRx.Match(text) is { Success: true } b) return Clean(b.Groups[1].Value);
            // A line with "Present" in the work history: the company name on it (or on the line just above).
            for (var i = 0; i < lines.Count; i++)
            {
                if (!PresentLineRx.IsMatch(lines[i]) || !Regex.IsMatch(lines[i], @"(19|20)\d{2}|present", Opt)) continue;
                foreach (var candidate in new[] { lines[i], i > 0 ? lines[i - 1] : string.Empty, i + 1 < lines.Count ? lines[i + 1] : string.Empty })
                {
                    if (CompanySuffixRx.Match(candidate) is { Success: true } c) return Clean(c.Groups[1].Value);
                }
            }
            return CompanySuffixRx.Match(text) is { Success: true } d ? Clean(d.Groups[1].Value) : null;
        }

        private static string? FindLocation(string text, List<string> lines)
        {
            if (LocationLabelRx.Match(text) is { Success: true } m)
            {
                var v = m.Groups[1].Value.Trim();
                var city = Cities.FirstOrDefault(c => v.Contains(c, StringComparison.OrdinalIgnoreCase));
                if (city is not null) return Normalise(city);
                if (v.Length <= 30 && !v.Contains("street", StringComparison.OrdinalIgnoreCase)) return TitleCase(v.Split(' ').Take(3).Aggregate((x, y) => $"{x} {y}"));
            }
            var top = string.Join('\n', lines.Take(12));
            var found = Cities.FirstOrDefault(c => Regex.IsMatch(top, $@"\b{Regex.Escape(c)}\b", Opt, Timeout));
            return found is null ? null : Normalise(found);
        }

        private static string Normalise(string city) => city switch
        {
            "Bangalore" => "Bengaluru", "Gurgaon" => "Gurugram", "Cochin" => "Kochi", "Mysore" => "Mysuru", "Mangalore" => "Mangaluru",
            "Vizag" => "Visakhapatnam", "Trivandrum" => "Thiruvananthapuram", "New Delhi" => "Delhi", _ => city
        };

        private static decimal? Number(Match m) =>
            m.Success && decimal.TryParse(m.Groups[1].Value, NumberStyles.Number, CultureInfo.InvariantCulture, out var v) && v is > 0 and < 500 ? v : null;

        private static string? Clean(string v)
        {
            v = Regex.Replace(v, @"\s+", " ").Trim().Trim('-', '–', ':', '.', ',');
            return v.Length is >= 2 and <= 100 ? v : null;
        }

        private static string Clip(string v, int max) => v.Length <= max ? v : v[..max];

        private static string TitleCase(string v)
        {
            v = Regex.Replace(v.Trim(), @"\s+", " ");
            return v == v.ToUpperInvariant() || v == v.ToLowerInvariant()
                ? CultureInfo.InvariantCulture.TextInfo.ToTitleCase(v.ToLowerInvariant())
                : v;
        }

        private static T? Safe<T>(Func<T?> f)
        {
            try { return f(); }
            catch (RegexMatchTimeoutException) { return default; }
        }
    }
}
