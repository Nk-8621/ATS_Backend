namespace Ats.Api.Logic.Responses
{
    /// <summary>Error body returned by every endpoint: { code, message, details, errors }.</summary>
    public class ErrorResponse
    {
        public int Code { get; set; }
        public string Message { get; set; } = string.Empty;
        public string? Details { get; set; }
        public IDictionary<string, string[]>? Errors { get; set; }
    }
}
