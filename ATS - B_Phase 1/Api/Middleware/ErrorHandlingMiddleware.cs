using Ats.Logic.Common;

namespace Ats.Api.Middleware;

/// <summary>
/// Turns exceptions into the standard error body. Known business errors keep their status and message;
/// anything unexpected is logged in full and returned as a generic 500.
/// In Development only, the 500 message also includes the underlying error (e.g. the SQL Server message)
/// so problems can be diagnosed from the browser. Other environments never show internal details.
/// </summary>
public sealed class ErrorHandlingMiddleware(RequestDelegate next, ILogger<ErrorHandlingMiddleware> logger, IHostEnvironment env)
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
            var message = "Something went wrong on the server. Please try again.";
            if (env.IsDevelopment())
            {
                var root = ex.GetBaseException();
                message += $" [Development detail: {root.GetType().Name}: {root.Message}]";
            }
            await WriteAsync(context, StatusCodes.Status500InternalServerError, new ApiErrorResponse(message));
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
