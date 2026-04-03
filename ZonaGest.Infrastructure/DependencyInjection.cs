using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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
        services.AddDbContext<ZonaGestDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("DefaultConnection")));
        services.AddScoped<IZonaGestAppService, ZonaGestAppService>();
        return services;
    }
}
