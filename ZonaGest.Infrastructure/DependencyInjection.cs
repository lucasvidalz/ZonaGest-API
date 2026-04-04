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
                "Connection string ausente: defina ConnectionStrings__DefaultConnection ou a variável DATABASE_URL (o plugin PostgreSQL do Railway injeta DATABASE_URL automaticamente).");
        }

        services.AddDbContext<ZonaGestDbContext>(options =>
            options.UseNpgsql(postgresConnection));
        services.AddScoped<IZonaGestAppService, ZonaGestAppService>();
        return services;
    }

    /// <summary>
    /// Railway (e outros) expõem postgres em DATABASE_URL; ASP.NET usa ConnectionStrings:DefaultConnection.
    /// </summary>
    private static string? ResolvePostgresConnectionString(IConfiguration configuration)
    {
        var fromConfig = configuration.GetConnectionString("DefaultConnection");
        if (!string.IsNullOrWhiteSpace(fromConfig))
            return fromConfig.Trim();

        var url = configuration["DATABASE_URL"];
        if (string.IsNullOrWhiteSpace(url))
            return null;

        url = url.Trim();
        if (url.StartsWith("postgres://", StringComparison.OrdinalIgnoreCase) ||
            url.StartsWith("postgresql://", StringComparison.OrdinalIgnoreCase))
            return BuildNpgsqlFromDatabaseUrl(url);

        return url;
    }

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
