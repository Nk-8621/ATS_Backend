using Ats.Logic.Auth;
using Ats.Repository.Users;

namespace Ats.Logic.Users;

/// <summary>User shape returned to the frontend.</summary>
public sealed record UserSummaryDto(int UserId, string FullName, string Role);

public sealed class UserService(IUserRepository users, ICurrentUserAccessor currentUser)
{
    public static string ToRole(string roleCode) => roleCode == RoleCodes.HrManager ? "HR Manager" : "Recruiter";

    /// <summary>The signed-in user.</summary>
    public UserSummaryDto Me()
    {
        var me = currentUser.User;
        return new UserSummaryDto(me.UserId, me.FullName, ToRole(me.RoleCode));
    }

    /// <summary>Active recruiters for dropdowns (requires a signed-in user).</summary>
    public async Task<IReadOnlyList<UserSummaryDto>> RecruitersAsync(CancellationToken ct)
    {
        _ = currentUser.User;
        var list = await users.ListActiveAsync(RoleCodes.Recruiter, ct);
        return list.Select(ToSummary).ToList();
    }

    /// <summary>All active users (development sign-in picker only; no sign-in needed).</summary>
    public async Task<IReadOnlyList<UserSummaryDto>> AllActiveAsync(CancellationToken ct)
    {
        var list = await users.ListActiveAsync(null, ct);
        return list.Select(ToSummary).ToList();
    }

    /// <summary>Looks up an active user to sign in (used by the development sign-in middleware).</summary>
    public async Task<CurrentUser?> FindActiveAsync(int userId, CancellationToken ct)
    {
        var user = await users.GetByIdAsync(userId, ct);
        return user is { IsActive: true } ? new CurrentUser(user.UserId, user.FullName, user.RoleCode) : null;
    }

    private static UserSummaryDto ToSummary(UserRecord u) => new(u.UserId, u.FullName, ToRole(u.RoleCode));
}
