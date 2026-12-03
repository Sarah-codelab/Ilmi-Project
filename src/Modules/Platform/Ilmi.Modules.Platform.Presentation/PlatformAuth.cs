using System.Security.Claims;
using Ilmi.Modules.Platform.Application.Abstractions;
using Microsoft.AspNetCore.Http;

namespace Ilmi.Modules.Platform.Presentation;

/// <summary>
/// The session scheme registered by Users &amp; Identity (AddUsersIdentityPresentation). Platform only names it, because it may not
/// reference another module's Presentation. A test asserts it equals SessionAuthentication.Scheme.
/// </summary>
public static class PlatformAuth
{
    public const string SessionScheme = "IlmiSession";
}

/// <summary>The signed-in user of the current HTTP request (the session handler puts the user id in NameIdentifier).</summary>
public sealed class HttpCurrentUser(IHttpContextAccessor accessor) : ICurrentUser
{
    public Guid? UserId =>
        Guid.TryParse(accessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;
}
