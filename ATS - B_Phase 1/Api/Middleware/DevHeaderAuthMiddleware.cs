using Ats.Api.Auth;
using Ats.Logic.Common;
using Ats.Logic.Users;

namespace Ats.Api.Middleware;

/// <summary>
/// DEVELOPMENT-ONLY sign-in: the caller says who they are in the X-User-Id header.
/// Replaced by username/password + JWT login (task T08). Program.cs refuses to start
/// with this enabled outside the Development environment.
/// </summary>
public sealed class DevHeaderAuthMiddleware(RequestDelegate next)
{
    public const string HeaderName = "X-User-Id";

    public async Task InvokeAsync(HttpContext context, UserService users)
    {
        var path = context.Request.Path;
        if (path.StartsWithSegments("/api") && !path.StartsWithSegments("/api/dev"))
        {
            if (!int.TryParse(context.Request.Headers[HeaderName], out var userId))
            {
                throw new UnauthorizedException("Not signed in. Choose a user (development sign-in).");
            }

            var user = await users.FindActiveAsync(userId, context.RequestAborted)
                ?? throw new UnauthorizedException("Unknown or inactive user.");

            context.Items[HttpCurrentUserAccessor.ItemKey] = user;
        }

        await next(context);
    }
}
