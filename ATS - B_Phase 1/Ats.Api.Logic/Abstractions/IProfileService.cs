using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;
using Microsoft.AspNetCore.Http;

namespace Ats.Api.Logic.Abstractions
{
    public interface IProfileService
    {
        Task<List<ProfileDto>> GetProfilesAsync(int requisitionId, CancellationToken ct);
        Task<List<CandidateSourceDto>> GetSourcesAsync(CancellationToken ct);
        Task<ProfileDto> AddProfileAsync(int requisitionId, SaveProfileRequest? request, CancellationToken ct);
        Task<ProfileDto> UpdateProfileAsync(int requisitionId, int candidateId, SaveProfileRequest? request, CancellationToken ct);
        Task<DocumentDto> UploadResumeAsync(int requisitionId, int candidateId, IFormFile? file, CancellationToken ct);
        Task<DocumentDto> UploadPanAsync(int requisitionId, int candidateId, IFormFile? file, CancellationToken ct);
        Task<StoredFileDto> GetResumeFileAsync(int requisitionId, int candidateId, CancellationToken ct);
        Task<StoredFileDto> GetPanFileAsync(int requisitionId, int candidateId, CancellationToken ct);
    }
}
