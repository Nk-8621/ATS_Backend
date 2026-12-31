using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface ICandidateService
    {
        Task<List<CandidateListItemDto>> GetCandidatesAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct);
        Task<CandidateListItemDto> MarkKekaPushedAsync(int applicationId, CancellationToken ct);
        Task<CandidateDetailDto> GetCandidateAsync(int applicationId, CancellationToken ct);
        Task<List<TrackEventDto>> GetTrackAsync(int applicationId, CancellationToken ct);
        Task DeleteCandidateAsync(int applicationId, CancellationToken ct);
    }
}
