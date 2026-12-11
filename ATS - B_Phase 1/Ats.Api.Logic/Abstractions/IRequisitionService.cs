using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface IRequisitionService
    {
        Task<List<RequisitionDto>> GetRequisitionsAsync(int? recruiterUserId, CancellationToken ct);
        Task<RequisitionDto> GetRequisitionAsync(int requisitionId, CancellationToken ct);
        Task<RequisitionDto> CreateRequisitionAsync(CreateRequisitionRequest? request, CancellationToken ct);
        Task<RequisitionDto> UpdateStatusAsync(int requisitionId, UpdateRequisitionStatusRequest? request, CancellationToken ct);
        Task<RequisitionDto> AssignRecruiterAsync(int requisitionId, AssignRecruiterRequest? request, CancellationToken ct);
        Task<RequisitionDto> UpdateRequisitionAsync(int requisitionId, UpdateRequisitionRequest? request, CancellationToken ct);
        Task<List<TimelineItemDto>> GetTimelineAsync(int requisitionId, CancellationToken ct);
    }
}
