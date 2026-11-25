using FinOps.Application.Modules.Fiscal.Dtos;

namespace FinOps.Application.Modules.Fiscal;

public interface IFiscalService
{
    Task<IReadOnlyList<FiscalYearDto>> ListYearsAsync(CancellationToken cancellationToken);

    Task<FiscalYearDto> GetYearAsync(int fiscalYearId, CancellationToken cancellationToken);

    Task<FiscalYearDto> CreateYearAsync(CreateFiscalYearRequest request, CancellationToken cancellationToken);

    Task<IReadOnlyList<FiscalPeriodDto>> ListPeriodsAsync(int fiscalYearId, CancellationToken cancellationToken);

    Task<FiscalPeriodDto?> GetCurrentPeriodAsync(CancellationToken cancellationToken);

    Task<FiscalPeriodDto> ClosePeriodAsync(int periodId, CancellationToken cancellationToken);

    Task<FiscalPeriodDto> ReopenPeriodAsync(
        int periodId,
        ReopenPeriodRequest request,
        CancellationToken cancellationToken);
}
