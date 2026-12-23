using System.Security.Cryptography;
using System.Text;
using Ats.Api.Logic.Options;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Extensions.Options;

namespace Ats.Api.AttributeFilters
{
    /// <summary>
    /// For the Data Science scoring app (no user sign-in): the caller must send the secret from
    /// AtsScoring:ApiKey in the X-Api-Key header. If no key is configured the endpoints are switched off.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class ScoringApiKeyAttribute : Attribute, IAuthorizationFilter
    {
        public const string HeaderName = "X-Api-Key";

        public void OnAuthorization(AuthorizationFilterContext context)
        {
            var options = context.HttpContext.RequestServices.GetRequiredService<IOptions<AtsScoringOptions>>().Value;
            if (string.IsNullOrWhiteSpace(options.ApiKey))
            {
                context.Result = Error(StatusCodes.Status503ServiceUnavailable, "ATS scoring is not set up: add AtsScoring:ApiKey to the API settings.");
                return;
            }

            var sent = context.HttpContext.Request.Headers[HeaderName].ToString();
            var ok = sent.Length > 0 && CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(sent), Encoding.UTF8.GetBytes(options.ApiKey));
            if (!ok)
            {
                context.Result = Error(StatusCodes.Status401Unauthorized, $"Missing or wrong {HeaderName}.");
            }
        }

        private static JsonResult Error(int code, string message) =>
            new(new ErrorResponse { Code = code, Message = message }) { StatusCode = code };
    }
}
