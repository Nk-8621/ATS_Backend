using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Requests;

namespace Ats.Api.Logic.Abstractions
{
    public interface IInterviewService
    {
        Task<List<InterviewListItemDto>> GetInterviewsAsync(DateTime? from, DateTime? to, int? recruiterUserId, int? applicationId, CancellationToken ct);
        Task<InterviewDetailDto> GetInterviewAsync(int interviewId, CancellationToken ct);
        Task<List<SchedulableCandidateDto>> GetSchedulableAsync(CancellationToken ct);
        Task<List<InterviewerDto>> GetPanelAsync(CancellationToken ct);

        Task<InterviewerDto> AddPanelMemberAsync(AddPanelMemberDto? request, CancellationToken ct);
        Task<List<BusySlotDto>> GetBusySlotsAsync(DateOnly date, CancellationToken ct);
        Task<List<CriterionDto>> GetCriteriaAsync(string roundType, int applicationId, CancellationToken ct);
        Task<InterviewDetailDto> ScheduleAsync(SaveInterviewDetailsRequest? request, CancellationToken ct);
        Task<InterviewDetailDto> UpdateAsync(int interviewId, SaveInterviewDetailsRequest? request, CancellationToken ct);
        Task<InterviewDetailDto> RescheduleAsync(int interviewId, RescheduleInterviewRequest? request, CancellationToken ct);
        Task<InterviewDetailDto> CancelAsync(int interviewId, CancelInterviewRequest? request, CancellationToken ct);
        Task<InterviewDetailDto> MarkHeldAsync(int interviewId, CancellationToken ct);
        Task<InterviewDetailDto> SaveScorecardAsync(int interviewId, int interviewerId, SaveScorecardRequest? request, CancellationToken ct);
        Task DeletePanelMemberAsync(int interviewerId, CancellationToken ct);
    }
}
