using Ats.Api.Logic.CustomExceptions;
using Ats.Api.Logic.Responses;

namespace Ats.Api.Logic.Helpers
{
    /// <summary>Holds the signed-in user for the current request. Set by the sign-in middleware.</summary>
    public static class CurrentUserContextHelper
    {
        private static readonly AsyncLocal<UserDetail?> userDetails = new();

        public static UserDetail? UserDetail => userDetails.Value;

        public static void SetUserDetails(UserDetail? user)
        {
            userDetails.Value = user;
        }

        /// <summary>The signed-in user; throws NotSignedInException (401) when nobody is signed in.</summary>
        public static UserDetail GetRequiredUser() => userDetails.Value ?? throw new NotSignedInException();
    }
}
