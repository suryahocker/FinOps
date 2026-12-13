using FinOps.Application.Modules.Aging.Dtos;

namespace FinOps.Application.Modules.Aging;

/// <summary>
/// Receivables and payables aging using the BR-008 buckets. Both reports read posted
/// sub-ledger documents, so they always agree with the outstanding balances on screen.
/// </summary>
public interface IAgingService
{
    Task<AgingReportDto> GetReceivablesAgingAsync(AgingQuery query, CancellationToken cancellationToken);

    Task<AgingReportDto> GetPayablesAgingAsync(AgingQuery query, CancellationToken cancellationToken);
}
