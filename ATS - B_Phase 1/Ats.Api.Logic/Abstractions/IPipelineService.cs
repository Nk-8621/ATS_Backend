using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface IPipelineService
    {
        Task<List<PipelineItemDto>> GetPipelineAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct);
        Task<List<PipelineStageDto>> GetStagesAsync(CancellationToken ct);
        Task<List<PipelineItemDto>> UpdateStageAsync(UpdatePipelineStageRequest? request, CancellationToken ct);
        Task<PipelineItemDto> SubmitToClientAsync(int applicationId, SubmitToClientRequest? request, CancellationToken ct);
        Task<PipelineItemDto> SaveInterviewAsync(int applicationId, int stageId, SaveInterviewRequest? request, CancellationToken ct);
    }
}
