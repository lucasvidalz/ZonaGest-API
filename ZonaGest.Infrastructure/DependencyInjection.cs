using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using ZonaGest.Application.Abstractions;
using ZonaGest.Domain.Entities;
using ZonaGest.Infrastructure.Auth;
using ZonaGest.Infrastructure.Persistence;
using ZonaGest.Infrastructure.Services;

namespace ZonaGest.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<JwtOptions>(configuration.GetSection(JwtOptions.SectionName));
        services.AddSingleton<IJwtTokenService, JwtTokenService>();
        services.AddSingleton(_ => new PasswordHasher<AppUser>());
        var postgresConnection = ResolvePostgresConnectionString(configuration);
        if (string.IsNullOrWhiteSpace(postgresConnection))
        {
            throw new InvalidOperationException(
                "Connection string ausente ou inválida: use ConnectionStrings__DefaultConnection (formato Host=...;), ou DATABASE_URL / DATABASE_PUBLIC_URL (postgresql://...), ou variáveis PGHOST+PGUSER+PGPASSWORD+PGDATABASE. No Railway, conecte o Postgres ao serviço da API para injetar DATABASE_URL.");
        }

        services.AddDbContext<ZonaGestDbContext>(options =>
            options.UseNpgsql(postgresConnection));
        services.AddScoped<IZonaGestAppService, ZonaGestAppService>();
        return services;
    }

    /// <summary>
    /// Railway (e outros) expõem postgres em DATABASE_URL; ASP.NET usa ConnectionStrings:DefaultConnection.
    /// Se a URL for colada em DefaultConnection por engano, também convertemos (Npgsql não aceita postgresql:// como ADO.NET).
    /// </summary>
    private static string? ResolvePostgresConnectionString(IConfiguration configuration)
    {
        foreach (var raw in GetConnectionStringCandidates(configuration))
        {
            var normalized = NormalizePostgresConnectionRaw(raw);
            if (normalized != null)
                return normalized;
        }

        return null;
    }

    private static IEnumerable<string?> GetConnectionStringCandidates(IConfiguration configuration)
    {
        yield return configuration.GetConnectionString("DefaultConnection");
        yield return configuration["DATABASE_URL"];
        yield return configuration["DATABASE_PUBLIC_URL"];
        yield return BuildLibpqStyleConnectionString(configuration);
    }

    /// <summary>Variáveis estilo libpq que alguns templates expõem (PGHOST, PGUSER, …).</summary>
    private static string? BuildLibpqStyleConnectionString(IConfiguration configuration)
    {
        var host = configuration["PGHOST"];
        if (string.IsNullOrWhiteSpace(host))
            return null;

        var user = configuration["PGUSER"];
        if (string.IsNullOrWhiteSpace(user))
            return null;

        var password = configuration["PGPASSWORD"] ?? "";
        var database = configuration["PGDATABASE"];
        if (string.IsNullOrWhiteSpace(database))
            database = "postgres";

        if (!int.TryParse(configuration["PGPORT"], out var port) || port <= 0)
            port = 5432;

        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = host.Trim(),
            Port = port,
            Database = database.Trim(),
            Username = user.Trim(),
            Password = password,
        };

        if (host.Contains("railway.internal", StringComparison.OrdinalIgnoreCase) ||
            host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            builder.SslMode = SslMode.Prefer;
        else
            builder.SslMode = SslMode.Require;

        return builder.ConnectionString;
    }

    private static string? NormalizePostgresConnectionRaw(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;

        raw = raw.Trim().Trim('"');
        if (raw.Length == 0)
            return null;

        if (LooksLikePostgresUri(raw))
            return BuildNpgsqlFromDatabaseUrl(raw);

        try
        {
            var builder = new NpgsqlConnectionStringBuilder(raw);
            if (string.IsNullOrWhiteSpace(builder.Host))
                return null;
            return builder.ConnectionString;
        }
        catch (ArgumentException)
        {
            // Valor inválido em DefaultConnection (ex.: referência Railway não expandida) — tenta DATABASE_URL etc.
            return null;
        }
    }

    private static bool LooksLikePostgresUri(string s) =>
        s.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
        s.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase);

    private static string BuildNpgsqlFromDatabaseUrl(string databaseUrl)
    {
        var uri = new Uri(databaseUrl);
        var userInfo = uri.UserInfo.Split(':', 2);
        var user = Uri.UnescapeDataString(userInfo[0]);
        var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : "";
        var database = uri.AbsolutePath.TrimStart('/');
        if (string.IsNullOrEmpty(database))
            database = "postgres";

        var port = uri.Port > 0 ? uri.Port : 5432;
        var builder = new NpgsqlConnectionStringBuilder
        {
            Host = uri.Host,
            Port = port,
            Database = database,
            Username = user,
            Password = password,
        };

        // Host público do Railway → TLS; rede interna costuma funcionar com Prefer.
        if (uri.Host.Contains("railway.internal", StringComparison.OrdinalIgnoreCase) ||
            uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase))
            builder.SslMode = SslMode.Prefer;
        else
            builder.SslMode = SslMode.Require;

        return builder.ConnectionString;
    }
}
