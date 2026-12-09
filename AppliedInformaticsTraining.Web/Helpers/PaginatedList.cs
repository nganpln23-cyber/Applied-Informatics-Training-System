using Microsoft.EntityFrameworkCore;

namespace AppliedInformaticsTraining.Web.Helpers;

public interface IPagedResult
{
    int PageIndex { get; }
    int PageSize { get; }
    int TotalCount { get; }
    int TotalPages { get; }
}

/// <summary>Server-side pagination helper (shared by all list pages).</summary>
public class PaginatedList<T> : IPagedResult
{
    public PaginatedList(IReadOnlyList<T> items, int totalCount, int pageIndex, int pageSize)
    {
        Items = items;
        TotalCount = totalCount;
        PageIndex = pageIndex;
        PageSize = pageSize;
    }

    public IReadOnlyList<T> Items { get; }
    public int TotalCount { get; }
    public int PageIndex { get; }
    public int PageSize { get; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public bool HasPreviousPage => PageIndex > 1;
    public bool HasNextPage => PageIndex < TotalPages;

    public PaginatedList<TResult> Map<TResult>(Func<T, TResult> selector) =>
        new(Items.Select(selector).ToList(), TotalCount, PageIndex, PageSize);

    public static async Task<PaginatedList<T>> CreateAsync(IQueryable<T> source, int pageIndex, int pageSize)
    {
        pageSize = Math.Clamp(pageSize, 1, 100);
        var count = await source.CountAsync();
        var totalPages = Math.Max(1, (int)Math.Ceiling(count / (double)pageSize));
        pageIndex = Math.Clamp(pageIndex, 1, totalPages);

        var items = await source.Skip((pageIndex - 1) * pageSize).Take(pageSize).ToListAsync();
        return new PaginatedList<T>(items, count, pageIndex, pageSize);
    }
}

/// <summary>Model of the shared _Pager partial: keeps the current filters in every page link.</summary>
public class PagerModel
{
    public PagerModel(IPagedResult result, IDictionary<string, string?> routeValues)
    {
        PageIndex = result.PageIndex;
        PageSize = result.PageSize;
        TotalPages = result.TotalPages;
        TotalCount = result.TotalCount;
        RouteValues = routeValues
            .Where(kv => !string.IsNullOrWhiteSpace(kv.Value))
            .ToDictionary(kv => kv.Key, kv => kv.Value!);
    }

    public int PageIndex { get; }
    public int PageSize { get; }
    public int TotalPages { get; }
    public int TotalCount { get; }
    public Dictionary<string, string> RouteValues { get; }

    public int FirstItem => TotalCount == 0 ? 0 : (PageIndex - 1) * PageSize + 1;
    public int LastItem => Math.Min(PageIndex * PageSize, TotalCount);

    public Dictionary<string, string> ForPage(int page)
    {
        var values = new Dictionary<string, string>(RouteValues)
        {
            ["page"] = page.ToString()
        };
        return values;
    }
}