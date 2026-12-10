namespace Ats.Api.Logic.DTO
{
    /// <summary>ATS score of one candidate on one requisition, as shown in Requisitions → Profiles.</summary>
    public class AtsScoreDto
    {
        public int ApplicationId { get; set; }

        /// <summary>Latest request: Pending, Processing, Done or Failed.</summary>
        public string Status { get; set; } = string.Empty;
        public DateTime RequestedOn { get; set; }
        public string? FailReason { get; set; }

        /// <summary>From the latest completed request (kept while a re-score is running). Null if never scored.</summary>
        public decimal? Score { get; set; }
        public List<string> MatchedSkills { get; set; } = [];
        public DateTime? ScoredOn { get; set; }

        /// <summary>True when the resume or the JD changed after that score was made.</summary>
        public bool IsOutdated { get; set; }
    }

    /// <summary>Result of "Generate ATS score": how many were queued and which were skipped, with the reason.</summary>
    public class GenerateAtsScoresResponse
    {
        public int Queued { get; set; }
        public List<AtsScoreSkippedDto> Skipped { get; set; } = [];
        public List<AtsScoreDto> Scores { get; set; } = [];
    }

    public class AtsScoreSkippedDto
    {
        public int ApplicationId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public string Reason { get; set; } = string.Empty;
    }

    /// <summary>One item of work for the Data Science scoring app (GET /api/ats-scoring/pending).</summary>
    public class AtsScoringWorkItemDto
    {
        public int RequestId { get; set; }
        public int ApplicationId { get; set; }
        public int CandidateId { get; set; }
        public string CandidateName { get; set; } = string.Empty;
        public int RequisitionId { get; set; }
        public string ReqCode { get; set; } = string.Empty;
        public string RoleName { get; set; } = string.Empty;

        /// <summary>Full path of the resume file on the server, e.g. C:\ATS_Uploads\Resume\3f2a….pdf</summary>
        public string ResumeFilePath { get; set; } = string.Empty;
        public string ResumeFileName { get; set; } = string.Empty;

        /// <summary>JD key skills as a clean list.</summary>
        public List<string> JdKeySkills { get; set; } = [];

        /// <summary>The whole JD as text (role, experience, qualification, skills, responsibilities).</summary>
        public string JdText { get; set; } = string.Empty;
    }
}
