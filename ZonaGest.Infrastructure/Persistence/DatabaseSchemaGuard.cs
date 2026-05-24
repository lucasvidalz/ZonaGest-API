using Microsoft.EntityFrameworkCore;
using ZonaGest.Infrastructure.Persistence;

namespace ZonaGest.Infrastructure.Persistence;

public static class DatabaseSchemaGuard
{
    /// <summary>Garante coluna criada mesmo se a migração não tiver sido aplicada (ex.: deploy anterior sem Designer).</summary>
    public static async Task EnsureMustChangePasswordColumnAsync(
        ZonaGestDbContext db,
        CancellationToken ct = default)
    {
        await db.Database.ExecuteSqlRawAsync(
            """
            ALTER TABLE users
            ADD COLUMN IF NOT EXISTS "MustChangePassword" boolean NOT NULL DEFAULT false;
            """,
            ct);
    }
}
