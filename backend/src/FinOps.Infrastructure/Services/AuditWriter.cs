using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Controls;
using FinOps.Infrastructure.Persistence;

namespace FinOps.Infrastructure.Services;

/// <summary>
/// Writes audit events that no entity change would reveal: sign-in, sign-out, a blocked
/// self-approval, an administrator password reset, a period close.
/// </summary>
internal sealed class AuditWriter : IAuditWriter
{
    private readonly FinOpsDbContext _dbContext;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AuditWriter(FinOpsDbContext dbContext, ICurrentUser currentUser, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task WriteAsync(
        string action,
        string entityType,
        string entityId,
        string? details,
        CancellationToken cancellationToken)
    {
        var entry = new AuditLog(
            _currentUser.UserId,
            _currentUser.UserName,
            Guard.AgainstNullOrWhiteSpace(action),
            Guard.AgainstNullOrWhiteSpace(entityType),
            entityId ?? string.Empty,
            oldValues: null,
            newValues: details,
            _currentUser.IpAddress,
            _dateTimeProvider.UtcNow);

        await _dbContext.AuditLogs.AddAsync(entry, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
