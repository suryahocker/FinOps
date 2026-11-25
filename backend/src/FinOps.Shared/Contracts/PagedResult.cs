namespace FinOps.Shared.Contracts;

/// <summary>The single list envelope returned by every paged endpoint.</summary>
public sealed class PagedResult<T>
{
    public PagedResult(IReadOnlyList<T> items, int page, int pageSize, int totalCount)
    {
        Items = items ?? Array.Empty<T>();
        Page = page;
        PageSize = pageSize;
        TotalCount = totalCount;
    }

    public IReadOnlyList<T> Items { get; }

    public int Page { get; }

    public int PageSize { get; }

    public int TotalCount { get; }

    public int TotalPages
    {
        get { return PageSize <= 0 ? 0 : (int)Math.Ceiling(TotalCount / (double)PageSize); }
    }

    public static PagedResult<T> Empty(int page, int pageSize)
    {
        return new PagedResult<T>(Array.Empty<T>(), page, pageSize, 0);
    }
}
