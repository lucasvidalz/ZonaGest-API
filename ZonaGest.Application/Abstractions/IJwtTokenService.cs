using ZonaGest.Domain;

namespace ZonaGest.Application.Abstractions;

public interface IJwtTokenService
{
    string CreateToken(Guid userId, UserProfileType profile);
}
