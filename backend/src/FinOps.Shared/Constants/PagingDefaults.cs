namespace FinOps.Shared.Constants;

public static class PagingDefaults
{
    public const int DefaultPage = 1;
    public const int DefaultPageSize = 25;
    public const int MaxPageSize = 200;

    public static int NormalizePage(int page)
    {
        return page < 1 ? DefaultPage : page;
    }

    public static int NormalizePageSize(int pageSize)
    {
        return pageSize switch
        {
            < 1 => DefaultPageSize,
            > MaxPageSize => MaxPageSize,
            _ => pageSize
        };
    }
}
