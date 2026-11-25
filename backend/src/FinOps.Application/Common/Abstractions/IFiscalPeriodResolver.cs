using FinOps.Domain.Organization;

namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// Finds the accounting period a date belongs to. Every posting path resolves its period here so
/// the closed-period rule (BR-005) is applied the same way everywhere.
/// </summary>
public interface IFiscalPeriodResolver
{
    Task<FiscalPeriod> GetPeriodForDateAsync(DateOnly date, CancellationToken cancellationToken);

    Task<FiscalPeriod> GetOpenPeriodForDateAsync(DateOnly date, CancellationToken cancellationToken);

    Task<FiscalPeriod?> GetCurrentPeriodAsync(CancellationToken cancellationToken);
}
