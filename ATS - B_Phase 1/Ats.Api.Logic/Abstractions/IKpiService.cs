using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface IKpiService
    {
        Task<List<RecruiterKpiDto>> GetKpisAsync(string? month, CancellationToken ct);
        Task<List<RecruiterKpiDto>> SaveTargetsAsync(SaveKpiTargetsRequest? request, CancellationToken ct);
    }
}
