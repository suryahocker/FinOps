using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Common;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Infrastructure.Persistence.Repositories;

/// <summary>
/// One transaction boundary per business operation (BR-011), and the single place where database
/// failures are translated into the application's error contract.
/// </summary>
internal sealed class UnitOfWork : IUnitOfWork
{
    private const int UniqueConstraintViolation = 2627;
    private const int UniqueIndexViolation = 2601;
    private const int CheckConstraintViolation = 547;

    private readonly FinOpsDbContext _dbContext;
    private readonly Dictionary<Type, object> _repositories = new();

    public UnitOfWork(FinOpsDbContext dbContext) => _dbContext = dbContext;

    public IRepository<TEntity> Repository<TEntity>()
        where TEntity : BaseEntity, IAggregateRoot
    {
        if (_repositories.TryGetValue(typeof(TEntity), out var existing))
        {
            return (IRepository<TEntity>)existing;
        }

        var repository = new EfRepository<TEntity>(_dbContext);
        _repositories[typeof(TEntity)] = repository;

        return repository;
    }

    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Someone changed the row after it was loaded: the client must reload and retry.
            throw new ConflictException(ErrorMessages.ConcurrencyConflict);
        }
        catch (DbUpdateException exception) when (IsConstraintViolation(exception, out var message))
        {
            throw new ConflictException(message);
        }
    }

    public async Task<TResult> ExecuteInTransactionAsync<TResult>(
        Func<CancellationToken, Task<TResult>> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        // Nested calls join the outer transaction rather than opening a second one.
        if (_dbContext.Database.CurrentTransaction is not null)
        {
            return await operation(cancellationToken);
        }

        // Connection resiliency is enabled, so the transaction must be executed through the
        // execution strategy: the whole block is then retried as one unit on a transient fault.
        var executionStrategy = _dbContext.Database.CreateExecutionStrategy();

        return await executionStrategy.ExecuteAsync(async () =>
        {
            await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);

            var result = await operation(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return result;
        });
    }

    public async Task ExecuteInTransactionAsync(
        Func<CancellationToken, Task> operation,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(operation);

        await ExecuteInTransactionAsync<bool>(
            async token =>
            {
                await operation(token);
                return true;
            },
            cancellationToken);
    }

    /// <summary>
    /// Translates the database's own enforcement of the same business rules into a 409 the client
    /// can act on. A check-constraint hit means a domain rule leaked, so the message stays generic.
    /// </summary>
    private static bool IsConstraintViolation(DbUpdateException exception, out string message)
    {
        message = string.Empty;

        if (exception.InnerException is not SqlException sqlException)
        {
            return false;
        }

        switch (sqlException.Number)
        {
            case UniqueConstraintViolation:
            case UniqueIndexViolation:
                message = "A record with the same unique value already exists.";
                return true;
            case CheckConstraintViolation:
                message = "The change was refused because it would break a data integrity rule.";
                return true;
            default:
                return false;
        }
    }
}
