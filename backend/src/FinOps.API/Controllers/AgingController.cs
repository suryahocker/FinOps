using FinOps.Application.Modules.Aging;
using FinOps.Application.Modules.Aging.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>Receivables aging using the BR-008 buckets.</summary>
[Route(ApiRoutes.Aging.ReceivablesController)]
public sealed class ReceivablesAgingController : ApiControllerBase
{
    private readonly IAgingService _agingService;

    public ReceivablesAgingController(IAgingService agingService)
    {
        _agingService = agingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AgingReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AgingReportDto>> GetAsync([FromQuery] AgingQuery query)
    {
        return Ok(await _agingService.GetReceivablesAgingAsync(query, RequestCancelled));
    }
}

/// <summary>Payables aging using the BR-008 buckets.</summary>
[Route(ApiRoutes.Aging.PayablesController)]
public sealed class PayablesAgingController : ApiControllerBase
{
    private readonly IAgingService _agingService;

    public PayablesAgingController(IAgingService agingService)
    {
        _agingService = agingService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(AgingReportDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AgingReportDto>> GetAsync([FromQuery] AgingQuery query)
    {
        return Ok(await _agingService.GetPayablesAgingAsync(query, RequestCancelled));
    }
}
