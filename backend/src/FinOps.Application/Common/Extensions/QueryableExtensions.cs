using System.Linq.Expressions;
using FinOps.Shared.Contracts;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Common.Extensions;

/// <summary>
/// Paging and conditional filtering helpers. Every list endpoint pages in the database through
/// these, so no service hand-rolls Skip/Take or counts in memory.
/// </summary>
public static class QueryableExtensions
{
    /// <summary>Counts and pages in the database and returns the standard list envelope.</summary>
    public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
        this IQueryable<T> source,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(source);

        var totalCount = await source.CountAsync(cancellationToken).ConfigureAwait(false);
        if (totalCount == 0)
        {
            return PagedResult<T>.Empty(page, pageSize);
        }

        var items = await source
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new PagedResult<T>(items, page, pageSize, totalCount);
    }

    /// <summary>Applies the filter only when the condition holds, keeping query builders flat.</summary>
    public static IQueryable<T> WhereIf<T>(
        this IQueryable<T> source,
        bool condition,
        Expression<Func<T, bool>> predicate) =>
        condition ? source.Where(predicate) : source;

    public static IQueryable<T> WhereIfHasText<T>(
        this IQueryable<T> source,
        string? text,
        Func<string, Expression<Func<T, bool>>> predicateFactory)
    {
        ArgumentNullException.ThrowIfNull(predicateFactory);

        return string.IsNullOrWhiteSpace(text)
            ? source
            : source.Where(predicateFactory(text.Trim()));
    }

    public static IOrderedQueryable<T> OrderByDirection<T, TKey>(
        this IQueryable<T> source,
        Expression<Func<T, TKey>> keySelector,
        bool descending) =>
        descending ? source.OrderByDescending(keySelector) : source.OrderBy(keySelector);
}
