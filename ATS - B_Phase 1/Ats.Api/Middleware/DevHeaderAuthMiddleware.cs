using Ats.Api.Logic.Abstractions;
using Ats.Api.Logic.Helpers;
using Ats.Api.Logic.Responses;

namespace Ats.Api.Middleware
{
    /// <summary>
    /// DEVELOPMENT-ONLY sign-in: the caller says who they are in the X-User-Id header.
    /// Will be replaced by the real login (task T08), in the same way as the company JwtMiddleware:
    /// the user is stored in HttpContext.Items["User"] and CurrentUserContextHelper.
    /// Program.cs refuses to start with this enabled outside the Development environment.
    /// </summary>
    public sealed class DevHeaderAuthMiddleware
    {
        public const string HeaderName = "X-User-Id";
        private readonly RequestDelegate _next;

        public DevHeaderAuthMiddleware(RequestDelegate next)
        {
            _next = next;
        }

        public async Task Invoke(HttpContext context, IUserService userService, ILogger<DevHeaderAuthMiddleware> log)
        {
            var header = context.Request.Headers[HeaderName].ToString();
            if (!string.IsNullOrWhiteSpace(header))
            {
                var user = int.TryParse(header, out var userId)
                    ? await userService.FindActiveUserAsync(userId, context.RequestAborted)
                    : null;

                if (user == null)
                {
                    log.LogWarning("Development sign-in failed for {Header} = {Value}", HeaderName, header);
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    await context.Response.WriteAsJsonAsync(new ErrorResponse
                    {
                        Code = StatusCodes.Status401Unauthorized,
                        Message = "Unknown or inactive user."
                    });
                    return;
                }

                context.Items["User"] = user;
                CurrentUserContextHelper.SetUserDetails(user);
            }

            await _next(context);
        }
    }
}
