using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ZonaGest.Application.Abstractions;
using ZonaGest.Domain;

namespace ZonaGest.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static CurrentUser ToCurrentUser(this ClaimsPrincipal user)
    {
        var idStr = user.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? user.FindFirstValue(JwtRegisteredClaimNames.Sub);
        if (string.IsNullOrEmpty(idStr) || !Guid.TryParse(idStr, out var id))
            throw new UnauthorizedAccessException();
        var roleStr = user.FindFirstValue("role");
        if (string.IsNullOrEmpty(roleStr) || !Enum.TryParse<UserProfileType>(roleStr, out var profile))
            throw new UnauthorizedAccessException();
        return new CurrentUser(id, profile);
    }
}
