using System.Text;
using Microsoft.Extensions.Configuration;

namespace ZonaGest.Infrastructure.Auth;

public static class JwtConfiguration
{
    public const int MinKeyBytes = 32;

    public static (string Key, string Issuer, string Audience, int ExpiryMinutes) Resolve(
        IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"]?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(key))
        {
            throw new InvalidOperationException(
                "Defina Jwt:Key (variável Jwt__Key no Railway, mínimo 32 caracteres).");
        }

        var keyBytes = Encoding.UTF8.GetBytes(key);
        if (keyBytes.Length < MinKeyBytes)
        {
            throw new InvalidOperationException(
                $"Jwt:Key muito curta ({keyBytes.Length} bytes). Use pelo menos {MinKeyBytes} caracteres UTF-8.");
        }

        var issuer = configuration["Jwt:Issuer"];
        if (string.IsNullOrWhiteSpace(issuer))
            issuer = "ZonaGest";

        var audience = configuration["Jwt:Audience"];
        if (string.IsNullOrWhiteSpace(audience))
            audience = "ZonaGestApp";

        var expiry = configuration.GetValue("Jwt:ExpiryMinutes", 10080);
        if (expiry <= 0)
            expiry = 10080;

        return (key, issuer, audience, expiry);
    }
}
