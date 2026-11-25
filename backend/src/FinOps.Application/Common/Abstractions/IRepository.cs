using System.Linq.Expressions;
using FinOps.Domain.Common;

namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// Aggregate access. Deliberately thin: it exposes IQueryable so callers keep every EF Core
/// capability (projection, paging, AsNoTracking) instead of hiding them behind bespoke methods.
/// </summary>
public interface IRepository<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    /// <summary>Tracked query, for loads that will be modified.</summary>
    IQueryable<TEntity> Query();

    /// <summary>Untracked query, for reads and DTO projections.</summary>
    IQueryable<TEntity> QueryReadOnly();

    Task<TEntity?> FindByIdAsync(int id, CancellationToken cancellationToken);

    /// <summary>Loads the aggregate or throws NotFoundException, so callers never null-check.</summary>
    Task<TEntity> GetRequiredAsync(int id, CancellationToken cancellationToken);

    Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken);

    Task AddAsync(TEntity entity, CancellationToken cancellationToken);

    void Remove(TEntity entity);

    /// <summary>
    /// Applies the client's base64 row version as the original value so a stale update fails with
    /// a concurrency conflict instead of silently overwriting someone else's change. A null or
    /// empty value leaves the loaded version in place.
    /// </summary>
    void SetOriginalRowVersion(TEntity entity, string? base64RowVersion);
}
