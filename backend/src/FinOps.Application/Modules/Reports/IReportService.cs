using FinOps.Application.Modules.Reports.Dtos;

namespace FinOps.Application.Modules.Reports;

public interface IReportService
{
    Task<TrialBalanceDto> GetTrialBalanceAsync(TrialBalanceQuery query, CancellationToken cancellationToken);

    Task<ProfitAndLossDto> GetProfitAndLossAsync(ProfitAndLossQuery query, CancellationToken cancellationToken);
}
