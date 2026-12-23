using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;
using Microsoft.AspNetCore.Http;

namespace Ats.Api.Logic.Abstractions
{
    public interface IJobDescriptionService
    {
        Task<List<JdListItemDto>> GetJobDescriptionListAsync(CancellationToken ct);
        Task<JobDescriptionDto> GetJobDescriptionAsync(int requisitionId, CancellationToken ct);
        Task<JobDescriptionDto> CreateRequisitionWithJobDescriptionAsync(CreateJobDescriptionRequest? request, CancellationToken ct);
        Task<JobDescriptionDto> SaveJobDescriptionAsync(int requisitionId, SaveJobDescriptionRequest? request, CancellationToken ct);
        Task<JdFileDto> UploadJdFileAsync(int requisitionId, IFormFile? file, CancellationToken ct);
        Task<StoredFileDto> GetJdFileAsync(int requisitionId, CancellationToken ct);
        Task<JdExtractDto> ExtractAsync(IFormFile? file, CancellationToken ct);
    }
}
