namespace Ats.Api.Logic.CustomExceptions
{
    /// <summary>Base class for business errors with a known HTTP status. The message is safe to show to users.</summary>
    public abstract class AtsException : Exception
    {
        protected AtsException(int statusCode, string message, IDictionary<string, string[]>? errors = null)
            : base(message)
        {
            StatusCode = statusCode;
            Errors = errors;
        }

        public int StatusCode { get; }

        /// <summary>Field errors (camelCase keys, as the frontend expects). Only set for validation errors.</summary>
        public IDictionary<string, string[]>? Errors { get; }
    }
}
