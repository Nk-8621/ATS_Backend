using Ats.Api.Logic.DTO;
using Microsoft.AspNetCore.Http;

namespace Ats.Api.Logic.Abstractions
{
    public interface IResumeExtractService
    {
        Task<ResumeExtractDto> ExtractAsync(IFormFile? file, CancellationToken ct);
    }
}
