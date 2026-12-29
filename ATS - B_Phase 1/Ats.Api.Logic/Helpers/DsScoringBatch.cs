using System.Text.Json.Serialization;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>What "Generate" sends to the DS app for one requisition (POST /api/internal/ats/score-batch).</summary>
    public sealed class DsScoringBatch
    {
        [JsonPropertyName("reqId")] public int ReqId { get; set; }
        [JsonPropertyName("reqCode")] public string ReqCode { get; set; } = string.Empty;
        [JsonPropertyName("roleName")] public string RoleName { get; set; } = string.Empty;

        /// <summary>Stored JD file name under FileStorage:RootPath/JD (null when the JD has no file). Backup only.</summary>
        [JsonPropertyName("jdFileName")] public string? JdFileName { get; set; }

        /// <summary>The JD as text (role, experience, qualification, skills): what the DS app scores against.</summary>
        [JsonPropertyName("jdText")] public string JdText { get; set; } = string.Empty;
        [JsonPropertyName("jdKeySkills")] public List<string> JdKeySkills { get; set; } = [];
        [JsonPropertyName("jdUpdatedOn")] public string JdUpdatedOn { get; set; } = string.Empty;
        [JsonPropertyName("candidates")] public List<DsScoringCandidate> Candidates { get; set; } = [];
    }

    public sealed class DsScoringCandidate
    {
        /// <summary>AtsScoreRequests.RequestId: the DS app answers on /api/ats-scoring/{requestId}/result.</summary>
        [JsonPropertyName("requestId")] public int RequestId { get; set; }
        [JsonPropertyName("applicationId")] public int ApplicationId { get; set; }
        [JsonPropertyName("candidateId")] public int CandidateId { get; set; }
        [JsonPropertyName("candidateName")] public string CandidateName { get; set; } = string.Empty;

        /// <summary>Stored resume file name under FileStorage:RootPath/Resume.</summary>
        [JsonPropertyName("resumeFileName")] public string ResumeFileName { get; set; } = string.Empty;
        [JsonPropertyName("resumeOriginalName")] public string ResumeOriginalName { get; set; } = string.Empty;
        [JsonPropertyName("resumeDocumentId")] public int ResumeDocumentId { get; set; }
    }
}
