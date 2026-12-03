using Ats.Logic.Common;

namespace Ats.Api.Middleware;

/// <summary>
/// Turns exceptions into the standard error body. Known business errors keep their status and message;
/// anything unexpected is logged in full and returned as a generic 500 (no stack traces to users).
/// </summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (AppException ex)
        {
            logger.LogWarning("{Method} {Path} -> {Status}: {Message}",
                context.Request.Method, context.Request.Path, ex.StatusCode, ex.Message);
            await WriteAsync(context, ex.StatusCode,
                new ApiErrorResponse(ex.Message, ex.Errors.Count > 0 ? ex.Errors : null));
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            // Client went away; nothing to send.
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Unhandled error for {Method} {Path}", context.Request.Method, context.Request.Path);
            await WriteAsync(context, StatusCodes.Status500InternalServerError,
                new ApiErrorResponse("Something went wrong on the server. Please try again."));
        }
    }

    private static Task WriteAsync(HttpContext context, int status, ApiErrorResponse body)
    {
        if (context.Response.HasStarted)
        {
            return Task.CompletedTask;
        }
        context.Response.Clear();
        context.Response.StatusCode = status;
        return context.Response.WriteAsJsonAsync(body);
    }
}
