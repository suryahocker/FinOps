using FinOps.Domain.Common;

namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// One transaction boundary per business operation (BR-011). Repositories are reached through the
/// unit of work so every repository in a request shares the same change tracker and transaction.
/// </summary>
public interface IUnitOfWork
{
    IRepository<TEntity> Repository<TEntity>()
        where TEntity : BaseEntity, IAggregateRoot;

    Task<int> SaveChangesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Runs the operation inside an explicit database transaction. Used by multi-step financial
    /// operations such as posting a journal or allocating a receipt.
    /// </summary>
    Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken);

    Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken);
}
