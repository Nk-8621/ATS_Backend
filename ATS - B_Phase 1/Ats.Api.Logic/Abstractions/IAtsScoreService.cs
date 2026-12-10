using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface IAtsScoreService
    {
        /// <summary>Recruiter / HR Manager: queue a score for one or more candidates (skips any already being scored).</summary>
        Task<GenerateAtsScoresResponse> GenerateAsync(GenerateAtsScoresRequest? request, CancellationToken ct);

        /// <summary>Latest score state per application (for the Profiles list).</summary>
        Task<Dictionary<int, AtsScoreDto>> GetLatestAsync(IReadOnlyCollection<int> applicationIds, CancellationToken ct);

        /// <summary>Scoring app: take up to <paramref name="take"/> Pending requests and mark them Processing.</summary>
        Task<List<AtsScoringWorkItemDto>> ClaimPendingAsync(int? take, CancellationToken ct);

        /// <summary>Scoring app: save the score and matched skills.</summary>
        Task SaveResultAsync(int requestId, AtsScoreResultRequest? request, CancellationToken ct);

        /// <summary>Scoring app: mark a request as failed with the reason.</summary>
        Task SaveFailureAsync(int requestId, AtsScoreFailedRequest? request, CancellationToken ct);
    }
}
