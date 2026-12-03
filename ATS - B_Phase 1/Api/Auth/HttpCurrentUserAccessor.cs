using Ats.Logic.Auth;
using Ats.Logic.Common;

namespace Ats.Api.Auth;

/// <summary>Reads the signed-in user that the sign-in middleware stored on the request.</summary>
public sealed class HttpCurrentUserAccessor(IHttpContextAccessor http) : ICurrentUserAccessor
{
    public const string ItemKey = "ats.currentUser";

    public CurrentUser User =>
        http.HttpContext?.Items[ItemKey] as CurrentUser ?? throw new UnauthorizedException();
}
