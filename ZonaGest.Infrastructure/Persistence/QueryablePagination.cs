using Microsoft.EntityFrameworkCore;
using ZonaGest.Application;
using ZonaGest.Application.Dtos;

namespace ZonaGest.Infrastructure.Persistence;

internal static class QueryablePagination
{
    public static async Task<PagedResultDto<T>> ToPagedAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var (p, ps) = Pagination.Normalize(page, pageSize);
        var total = await query.CountAsync(ct);
        var items = await query.Skip((p - 1) * ps).Take(ps).ToListAsync(ct);
        return Pagination.Create(items, total, p, ps);
    }
}
