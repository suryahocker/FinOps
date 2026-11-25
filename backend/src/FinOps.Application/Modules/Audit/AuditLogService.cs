using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Audit.Dtos;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Audit;

/// <summary>
/// Read-only audit history (FR-AUD-002). There is deliberately no update or delete path anywhere
/// in the application; the database also denies both to the runtime login.
/// </summary>
internal sealed class AuditLogService : IAuditLogService
{
    private readonly IAppDbContext _dbContext;

    public AuditLogService(IAppDbContext dbContext) => _dbContext = dbContext;

    public async Task<PagedResult<AuditLogDto>> ListAsync(
        AuditLogQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var fromTimestamp = query.FromDate?.ToDateTime(TimeOnly.MinValue);
        var toTimestamp = query.ToDate?.AddDays(1).ToDateTime(TimeOnly.MinValue);

        return await _dbContext.AuditLogs
            .AsNoTracking()
            .WhereIfHasText(query.EntityType, text => entry => entry.EntityType == text)
            .WhereIfHasText(query.EntityId, text => entry => entry.EntityId == text)
            .WhereIfHasText(query.UserId, text => entry => entry.UserId == text)
            .WhereIfHasText(query.Action, text => entry => entry.Action == text)
            .WhereIf(fromTimestamp.HasValue, entry => entry.TimestampUtc >= fromTimestamp!.Value)
            .WhereIf(toTimestamp.HasValue, entry => entry.TimestampUtc < toTimestamp!.Value)
            .OrderByDescending(entry => entry.TimestampUtc)
            .ThenByDescending(entry => entry.Id)
            .Select(entry => new AuditLogDto(
                entry.Id,
                entry.UserId,
                entry.UserName,
                entry.Action,
                entry.EntityType,
                entry.EntityId,
                entry.OldValues,
                entry.NewValues,
                entry.IpAddress,
                entry.TimestampUtc))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }
}
