using Ats.Api.Logic.DTO;

namespace Ats.Api.Logic.Abstractions
{
    /// <summary>Screening and calling: list candidates to call and save call results.</summary>
    public interface IScreeningCallingService
    {
        Task<List<ScreeningResponseDto>> GetScreeningDetailsAsync(int? requisitionId, int? recruiterUserId, CancellationToken ct);

        Task<bool> UpdateScreeningAsync(UpdateScreeningRequestDto request, CancellationToken ct);
    }
}
