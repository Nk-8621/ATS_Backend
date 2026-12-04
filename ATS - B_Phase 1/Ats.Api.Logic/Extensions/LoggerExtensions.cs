using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.Responses;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;

namespace Ats.Api.Logic.Extensions
{
    public static class LoggerExtension
    {
        public static void LogInfo(this ILogger logger, string message, params object[] args)
        {
            logger.LogInformation(message, args);
        }

        public static void LogError(this ILogger logger, string message, Exception? ex)
        {
            if (ex != null)
            {
                logger.LogError(ex, message);
            }
            else
            {
                logger.LogError(message);
            }
        }

        /// <summary>
        /// Turns an exception into the standard error body { code, message, details, errors }.
        /// Business errors (AtsException) keep their status and message and are logged as warnings.
        /// Anything else is logged in full and returned with a common message; the underlying error is
        /// added to "details" in Development only.
        /// </summary>
        public static ObjectResult CreateHttpException(this ILogger logger, string errorMessage, Exception ex)
        {
            int statusCode = DetermineStatusCode(ex);
            var errorResponse = new ErrorResponse { Code = statusCode };

            if (ex is AtsException atsException)
            {
                logger.LogWarning("{ErrorMessage} -> {StatusCode}: {Message}", errorMessage, statusCode, ex.Message);
                errorResponse.Message = ex.Message;
                errorResponse.Errors = atsException.Errors is { Count: > 0 } ? atsException.Errors : null;
            }
            else
            {
                logger.LogError(errorMessage, ex);
                errorResponse.Message = GetCommonMessage(statusCode);
                if (IsDevelopment())
                {
                    var root = ex.GetBaseException();
                    errorResponse.Details = $"{root.GetType().Name}: {root.Message}";
                }
            }

            return new ObjectResult(errorResponse)
            {
                StatusCode = statusCode
            };
        }

        public static int DetermineStatusCode(Exception ex)
        {
            return ex switch
            {
                AtsException atsException => atsException.StatusCode,
                ArgumentNullException => 400, // Bad Request
                UnauthorizedAccessException => 401, // Unauthorized
                TimeoutException => 503, // Service Unavailable
                _ => 500 // Internal Server Error by default
            };
        }

        public static string GetCommonMessage(int statusCode)
        {
            return statusCode switch
            {
                400 => "The request was invalid or cannot be otherwise served.",
                401 => "You are not authorized to access this resource. Please contact the support team.",
                503 => "The server is temporarily unable to handle the request. Please try again later.",
                _ => "Something went wrong on the server. Please try again."
            };
        }

        private static bool IsDevelopment() =>
            string.Equals(Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"), "Development", StringComparison.OrdinalIgnoreCase);
    }
}
