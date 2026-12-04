namespace Ats.Api.Logic.CustomExceptions
{
    public class DataNotFoundException : AtsException
    {
        public DataNotFoundException(string message = "The requested item was not found.") : base(404, message)
        {
        }
    }
}
