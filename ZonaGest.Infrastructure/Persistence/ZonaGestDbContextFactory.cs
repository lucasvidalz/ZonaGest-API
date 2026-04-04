using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace ZonaGest.Infrastructure.Persistence;

/// <summary>Ferramentas EF (migrations) sem depender do projeto Web.</summary>
public sealed class ZonaGestDbContextFactory : IDesignTimeDbContextFactory<ZonaGestDbContext>
{
    public ZonaGestDbContext CreateDbContext(string[] args)
    {
        var o = new DbContextOptionsBuilder<ZonaGestDbContext>();
        o.UseNpgsql("Host=127.0.0.1;Database=zonagest_ef_design;Username=postgres;Password=postgres");
        return new ZonaGestDbContext(o.Options);
    }
}
