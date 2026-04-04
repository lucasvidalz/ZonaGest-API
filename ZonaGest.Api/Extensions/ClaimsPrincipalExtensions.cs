using System.Diagnostics.CodeAnalysis;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using ZonaGest.Application.Abstractions;
using ZonaGest.Domain;

namespace ZonaGest.Api.Extensions;

public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Lê sub/id e perfil do JWT. Usa vários tipos de claim porque o middleware pode mapear
    /// <c>role</c> para <see cref="ClaimTypes.Role"/> ou manter o nome curto do token.
    /// </summary>
    public static bool TryGetCurrentUser(this ClaimsPrincipal user, [NotNullWhen(true)] out CurrentUser? current)
    {
        current = null;
        var idStr = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (string.IsNullOrEmpty(idStr) || !Guid.TryParse(idStr, out var id))
            return false;

        var roleStr = user.FindFirstValue(ClaimTypes.Role)
            ?? user.FindFirstValue("role")
            ?? user.Claims.FirstOrDefault(c =>
                c.Type.Equals("role", StringComparison.OrdinalIgnoreCase)
                || c.Type.EndsWith("/role", StringComparison.OrdinalIgnoreCase))?.Value;

        if (string.IsNullOrEmpty(roleStr)
            || !Enum.TryParse<UserProfileType>(roleStr, ignoreCase: true, out var profile))
            return false;

        current = new CurrentUser(id, profile);
        return true;
    }

    public static CurrentUser ToCurrentUser(this ClaimsPrincipal user)
    {
        if (!TryGetCurrentUser(user, out var current) || current == null)
            throw new UnauthorizedAccessException();
        return current;
    }
}
