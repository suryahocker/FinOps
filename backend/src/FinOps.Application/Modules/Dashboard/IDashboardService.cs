using FinOps.Application.Modules.Dashboard.Dtos;

namespace FinOps.Application.Modules.Dashboard;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken);
}
