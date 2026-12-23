namespace Ats.Api.Logic.CustomExceptions
{
    public sealed class NotSignedInException : AtsException
    {
        public NotSignedInException(string message = "Please sign in.") : base(401, message)
        {
        }
    }
}
