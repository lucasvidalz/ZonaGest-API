using System.Text;
using Microsoft.Extensions.Configuration;

namespace ZonaGest.Infrastructure.Auth;

public static class JwtConfiguration
{
    public const int MinKeyBytes = 32;
    public const int DefaultExpiryMinutes = 10080;

    public static (string Key, string Issuer, string Audience, int ExpiryMinutes) Resolve(
        IConfiguration configuration)
    {
        var key = configuration["Jwt:Key"]?.Trim().Trim('"');
        if (string.IsNullOrWhiteSpace(key) || LooksLikePlaceholder(key, "Jwt__Key"))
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

        var issuer = NormalizeOptional(configuration["Jwt:Issuer"], "ZonaGest", "Jwt__Issuer");
        var audience = NormalizeOptional(configuration["Jwt:Audience"], "ZonaGestApp", "Jwt__Audience");
        var expiry = ParseExpiryMinutes(configuration["Jwt:ExpiryMinutes"]);

        return (key, issuer, audience, expiry);
    }

    private static string NormalizeOptional(string? raw, string fallback, string placeholderName)
    {
        if (string.IsNullOrWhiteSpace(raw) || LooksLikePlaceholder(raw, placeholderName))
            return fallback;
        return raw.Trim().Trim('"');
    }

    private static int ParseExpiryMinutes(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw) || LooksLikePlaceholder(raw, "Jwt__ExpiryMinutes"))
            return DefaultExpiryMinutes;

        return int.TryParse(raw.Trim().Trim('"'), out var parsed) && parsed > 0
            ? parsed
            : DefaultExpiryMinutes;
    }

    private static bool LooksLikePlaceholder(string value, string placeholderName) =>
        value.Trim().Equals(placeholderName, StringComparison.OrdinalIgnoreCase) ||
        value.Trim().StartsWith("${", StringComparison.Ordinal);
}
