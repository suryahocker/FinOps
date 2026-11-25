using FinOps.Application.Modules.Reports;
using FinOps.Application.Modules.Reports.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>The three MVP reports confirmed by decision A-2. Posted entries only.</summary>
[Route(ApiRoutes.Reports.Controller)]
public sealed class ReportsController : ApiControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService) => _reportService = reportService;

    [HttpGet(ApiRoutes.Reports.TrialBalance)]
    [ProducesResponseType(typeof(TrialBalanceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<TrialBalanceDto>> GetTrialBalanceAsync([FromQuery] TrialBalanceQuery query)
    {
        return Ok(await _reportService.GetTrialBalanceAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Reports.ProfitAndLoss)]
    [ProducesResponseType(typeof(ProfitAndLossDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ProfitAndLossDto>> GetProfitAndLossAsync(
        [FromQuery] ProfitAndLossQuery query)
    {
        return Ok(await _reportService.GetProfitAndLossAsync(query, RequestCancelled));
    }
}
