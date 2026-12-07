namespace Ats.Api.Logic.Common.Constants
{
    /// <summary>Same limits as the database columns and the frontend (shared/validators/validation.ts).</summary>
    public static class JdLimits
    {
        public const int ClientName = 150;
        public const int ExperienceRequired = 50;
        public const int Qualification = 150;
        public const int BudgetRange = 50;
        public const int NoticePeriod = 50;
        public const int KeySkills = 1000;
        public const int Responsibilities = 4000;
        public const int FileName = 255;
    }

    public static class DocumentOwnerTypes
    {
        public const string Requisition = "Requisition";
        public const string Candidate = "Candidate";
    }

    public static class DocumentTypes
    {
        public const string Jd = "JD";
        public const string Resume = "Resume";
        public const string Pan = "PAN";
    }

    public static class FileRules
    {
        /// <summary>500 KB, agreed on 3 Dec (matches CK_Documents_Size).</summary>
        public const int MaxFileBytes = 512_000;

        /// <summary>Allowed JD file types: extension → content type stored in Documents.</summary>
        public static readonly IReadOnlyDictionary<string, string> JdContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".doc"] = "application/msword",
            [".docx"] = "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
        };

        /// <summary>Allowed resume types (same as JD).</summary>
        public static readonly IReadOnlyDictionary<string, string> ResumeContentTypes = JdContentTypes;

        /// <summary>Allowed PAN copy types: a scan or photo, or a PDF.</summary>
        public static readonly IReadOnlyDictionary<string, string> PanContentTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            [".pdf"] = "application/pdf",
            [".jpg"] = "image/jpeg",
            [".jpeg"] = "image/jpeg",
            [".png"] = "image/png",
        };
    }
}
