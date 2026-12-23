using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace HemaFlow.Application;

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => PageSize == 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public class Paging
{
    public const int MaxPage = 1_000_000;
    public const int MaxPageSize = 100;

    [Range(1, MaxPage)] public int Page { get; set; } = 1;

    [Range(1, MaxPageSize)] public int PageSize { get; set; } = 20;
}

public static class PagedResultExtensions
{
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(this IQueryable<T> query,
        Paging paging, CancellationToken ct)
    {
        var page = Math.Clamp(paging.Page, 1, Paging.MaxPage);
        var pageSize = Math.Clamp(paging.PageSize, 1, Paging.MaxPageSize);

        var total = await query.CountAsync(ct);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PagedResult<T>(items, page, pageSize, total);
    }
}