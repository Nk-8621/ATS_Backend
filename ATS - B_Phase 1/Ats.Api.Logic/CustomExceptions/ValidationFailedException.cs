namespace Ats.Api.Logic.CustomExceptions
{
    public sealed class ValidationFailedException : AtsException
    {
        public ValidationFailedException(IDictionary<string, string[]> errors, string message = "Please fix the highlighted fields.")
            : base(400, message, errors)
        {
        }
    }
}
