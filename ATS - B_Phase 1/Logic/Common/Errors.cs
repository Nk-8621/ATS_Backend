namespace Ats.Logic.Common;

/// <summary>Standard error body returned by every endpoint: { message, errors? }.</summary>
public sealed record ApiErrorResponse(string Message, IDictionary<string, string[]>? Errors = null);

/// <summary>Base class for business errors that map to a known HTTP status (mapped by the Api's error middleware).</summary>
public abstract class AppException : Exception
{
    protected AppException(int statusCode, string message, IDictionary<string, string[]>? errors = null)
        : base(message)
    {
        StatusCode = statusCode;
        Errors = errors ?? new Dictionary<string, string[]>();
    }

    public int StatusCode { get; }
    public IDictionary<string, string[]> Errors { get; }
}

public sealed class ValidationFailedException(IDictionary<string, string[]> errors, string message = "Please fix the highlighted fields.")
    : AppException(400, message, errors);

public sealed class UnauthorizedException(string message = "Please sign in.")
    : AppException(401, message);

public sealed class ForbiddenException(string message = "You do not have access to this action.")
    : AppException(403, message);

public sealed class NotFoundException(string message = "The requested item was not found.")
    : AppException(404, message);

/// <summary>Collects field errors (camelCase keys, as the frontend expects).</summary>
public sealed class ValidationErrors
{
    private readonly Dictionary<string, List<string>> _errors = new();

    public void Add(string field, string message)
    {
        if (!_errors.TryGetValue(field, out var list))
        {
            list = new List<string>();
            _errors[field] = list;
        }
        list.Add(message);
    }

    public bool HasErrors => _errors.Count > 0;

    public void ThrowIfAny()
    {
        if (HasErrors)
        {
            throw new ValidationFailedException(_errors.ToDictionary(e => e.Key, e => e.Value.ToArray()));
        }
    }
}
