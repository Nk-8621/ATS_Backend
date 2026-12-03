using Ats.Logic.Users;
using Microsoft.AspNetCore.Mvc;

namespace Ats.Api.Controllers;

[ApiController]
[Produces("application/json")]
public sealed class UsersController(UserService users, IWebHostEnvironment env) : ControllerBase
{
    /// <summary>The signed-in user (name and role) for the page header and role-based tabs.</summary>
    [HttpGet("api/auth/me")]
    public UserSummaryDto Me() => users.Me();

    /// <summary>Active recruiters, for the HR Manager's recruiter dropdowns.</summary>
    [HttpGet("api/users/recruiters")]
    public Task<IReadOnlyList<UserSummaryDto>> Recruiters(CancellationToken ct) => users.RecruitersAsync(ct);

    /// <summary>DEVELOPMENT ONLY: users for the "Sign in as" picker. Returns 404 in other environments.</summary>
    [HttpGet("api/dev/users")]
    public async Task<ActionResult<IReadOnlyList<UserSummaryDto>>> DevUsers(CancellationToken ct)
    {
        if (!env.IsDevelopment())
        {
            return NotFound();
        }
        return Ok(await users.AllActiveAsync(ct));
    }
}
