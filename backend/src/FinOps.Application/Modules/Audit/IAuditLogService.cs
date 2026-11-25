using FinOps.Application.Modules.Audit.Dtos;

namespace FinOps.Application.Modules.Audit;

public interface IAuditLogService
{
    Task<PagedResult<AuditLogDto>> ListAsync(AuditLogQuery query, CancellationToken cancellationToken);
}
