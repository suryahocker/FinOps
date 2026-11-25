using FinOps.Shared.Constants;

namespace FinOps.Shared.Contracts;

/// <summary>Base class for list requests. Paging and sorting are normalised on assignment.</summary>
public abstract class PagedQuery
{
    private int _page = PagingDefaults.DefaultPage;
    private int _pageSize = PagingDefaults.DefaultPageSize;

    public int Page
    {
        get
        {
            return _page;
        }
        set
        {
            _page = PagingDefaults.NormalizePage(value);
        }
    }

    public int PageSize
    {
        get
        {
            return _pageSize;
        }
        set
        {
            _pageSize = PagingDefaults.NormalizePageSize(value);
        }
    }

    public string? SortBy { get; set; }

    public bool SortDescending { get; set; }

    public int Skip
    {
        get { return (Page - 1) * PageSize; }
    }
}
