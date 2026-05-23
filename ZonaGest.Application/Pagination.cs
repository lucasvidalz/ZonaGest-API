using ZonaGest.Application.Dtos;

namespace ZonaGest.Application;

public static class Pagination
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public static (int Page, int PageSize) Normalize(int page, int pageSize)
    {
        var p = page < 1 ? 1 : page;
        var ps = pageSize < 1 ? DefaultPageSize : Math.Min(pageSize, MaxPageSize);
        return (p, ps);
    }

    public static PagedResultDto<T> Create<T>(
        IReadOnlyList<T> items,
        int totalCount,
        int page,
        int pageSize) =>
        new(
            items,
            totalCount,
            page,
            pageSize,
            totalCount == 0 ? 0 : (int)Math.Ceiling(totalCount / (double)pageSize));
}
