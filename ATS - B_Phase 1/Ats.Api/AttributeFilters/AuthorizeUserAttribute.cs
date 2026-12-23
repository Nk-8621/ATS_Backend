using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Ats.Api.AttributeFilters
{
    /// <summary>
    /// Requires a signed-in user (set by the sign-in middleware in HttpContext.Items["User"]).
    /// Role rules (recruiter vs HR Manager) are checked in the Logic services.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AuthorizeUserAttribute : Attribute, IAuthorizationFilter
    {
        public void OnAuthorization(AuthorizationFilterContext context)
        {
            context.HttpContext.Items.TryGetValue("User", out var userObj);
            if (userObj is not UserDetail)
            {
                context.Result = new JsonResult(new ErrorResponse
                {
                    Code = StatusCodes.Status401Unauthorized,
                    Message = "Please sign in."
                })
                { StatusCode = StatusCodes.Status401Unauthorized };
            }
        }
    }
}
