using Ats.Repository.Users;

namespace Ats.Logic.Auth;

/// <summary>The signed-in user for the current request.</summary>
public sealed record CurrentUser(int UserId, string FullName, string RoleCode)
{
    public bool IsHrManager => RoleCode == RoleCodes.HrManager;
    public bool IsRecruiter => RoleCode == RoleCodes.Recruiter;
}

/// <summary>Implemented in Api (reads the signed-in user from the HTTP request).</summary>
public interface ICurrentUserAccessor
{
    /// <summary>Throws UnauthorizedException (401) when nobody is signed in.</summary>
    CurrentUser User { get; }
}
