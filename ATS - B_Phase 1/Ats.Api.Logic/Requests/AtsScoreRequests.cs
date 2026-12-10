namespace Ats.Api.Logic.Requests
{
    /// <summary>POST /api/ats-scores/generate - one or more candidates on requisitions the user can see.</summary>
    public class GenerateAtsScoresRequest
    {
        public List<int>? ApplicationIds { get; set; }
    }

    /// <summary>POST /api/ats-scoring/{requestId}/result - sent by the scoring app.</summary>
    public class AtsScoreResultRequest
    {
        /// <summary>0 to 100.</summary>
        public decimal? Score { get; set; }

        public List<string>? MatchedSkills { get; set; }
    }

    /// <summary>POST /api/ats-scoring/{requestId}/failed - sent by the scoring app when it cannot score.</summary>
    public class AtsScoreFailedRequest
    {
        public string? Reason { get; set; }
    }
}
