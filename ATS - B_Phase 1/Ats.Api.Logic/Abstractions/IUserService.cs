using Ats.Api.Logic.DTO;
using Ats.Api.Logic.Responses;

namespace Ats.Api.Logic.Abstractions
{
    public interface IUserService
    {
        UserSummaryDto GetCurrentUser();
        Task<List<UserSummaryDto>> GetRecruitersAsync(CancellationToken ct);
        Task<List<UserSummaryDto>> GetAllActiveUsersAsync(CancellationToken ct);
        Task<UserDetail?> FindActiveUserAsync(int userId, CancellationToken ct);
    }
}
