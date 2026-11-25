using System.Linq.Expressions;
using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Common;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Infrastructure.Persistence.Repositories;

/// <summary>
/// EF Core implementation of aggregate access. It stays thin on purpose: callers get IQueryable
/// so projection, paging and AsNoTracking remain available instead of being hidden.
/// </summary>
internal sealed class EfRepository<TEntity> : IRepository<TEntity>
    where TEntity : BaseEntity, IAggregateRoot
{
    private const string RowVersionPropertyName = "RowVersion";

    private readonly FinOpsDbContext _dbContext;

    public EfRepository(FinOpsDbContext dbContext) => _dbContext = dbContext;

    public IQueryable<TEntity> Query()
    {
        return _dbContext.Set<TEntity>();
    }

    public IQueryable<TEntity> QueryReadOnly()
    {
        return _dbContext.Set<TEntity>().AsNoTracking();
    }

    public async Task<TEntity?> FindByIdAsync(int id, CancellationToken cancellationToken)
    {
        return await _dbContext.Set<TEntity>().FirstOrDefaultAsync(entity => entity.Id == id, cancellationToken);
    }

    public async Task<TEntity> GetRequiredAsync(int id, CancellationToken cancellationToken)
    {
        var entity = await FindByIdAsync(id, cancellationToken);
        return Guard.AgainstMissingEntity(entity, typeof(TEntity).Name, id);
    }

    public Task<bool> AnyAsync(Expression<Func<TEntity, bool>> predicate, CancellationToken cancellationToken)
    {
        return _dbContext.Set<TEntity>().AnyAsync(predicate, cancellationToken);
    }

    public async Task AddAsync(TEntity entity, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(entity);
        await _dbContext.Set<TEntity>().AddAsync(entity, cancellationToken);
    }

    public void Remove(TEntity entity)
    {
        ArgumentNullException.ThrowIfNull(entity);
        _dbContext.Set<TEntity>().Remove(entity);
    }

    public void SetOriginalRowVersion(TEntity entity, string? base64RowVersion)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (string.IsNullOrWhiteSpace(base64RowVersion))
        {
            return;
        }

        var rowVersion = DecodeRowVersion(base64RowVersion);
        var property = _dbContext.Entry(entity)
            .Properties
            .FirstOrDefault(candidate => candidate.Metadata.Name == RowVersionPropertyName);

        if (property is not null)
        {
            property.OriginalValue = rowVersion;
        }
    }

    private static byte[] DecodeRowVersion(string base64RowVersion)
    {
        try
        {
            return Convert.FromBase64String(base64RowVersion);
        }
        catch (FormatException)
        {
            throw new ConflictException(ErrorMessages.ConcurrencyConflict);
        }
    }
}
