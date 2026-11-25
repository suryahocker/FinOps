using FinOps.Application.Modules.Dashboard;
using FinOps.Application.Modules.Dashboard.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Dashboard.Controller)]
public sealed class DashboardController : ApiControllerBase
{
    private readonly IDashboardService _dashboardService;

    public DashboardController(IDashboardService dashboardService) => _dashboardService = dashboardService;

    /// <summary>
    /// One call returning KPIs, the monthly trend, the expense breakdown, recent activity and the
    /// approval queue, so the dashboard never fires six requests (FR-DASH-001).
    /// </summary>
    [HttpGet(ApiRoutes.Dashboard.Summary)]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummaryAsync()
    {
        return Ok(await _dashboardService.GetSummaryAsync(RequestCancelled));
    }
}
