using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using ZonaGest.Application.Abstractions;
using ZonaGest.Domain;

namespace ZonaGest.Infrastructure.Auth;

public class JwtTokenService(IOptions<JwtOptions> options) : IJwtTokenService
{
    public string CreateToken(Guid userId, UserProfileType profile)
    {
        var o = options.Value;
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(o.Key));
        var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
        // ClaimTypes.Role: necessário para [Authorize(Roles = "ADMIN")]. "role" mantém compat. com leitura manual no token.
        var claims = new Claim[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()),
            new Claim(ClaimTypes.Role, profile.ToString()),
            new Claim("role", profile.ToString()),
        };
        var token = new JwtSecurityToken(
            issuer: o.Issuer,
            audience: o.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(o.ExpiryMinutes),
            signingCredentials: creds);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
