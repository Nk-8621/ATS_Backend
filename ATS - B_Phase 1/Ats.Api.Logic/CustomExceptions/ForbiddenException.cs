namespace Ats.Api.Logic.CustomExceptions
{
    public sealed class ForbiddenException : AtsException
    {
        public ForbiddenException(string message = "You do not have access to this action.") : base(403, message)
        {
        }
    }
}
