using FinOps.Application.Modules.Fiscal;
using FinOps.Application.Modules.Fiscal.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Fiscal.YearsController)]
public sealed class FiscalYearsController : ApiControllerBase
{
    private readonly IFiscalService _fiscalService;

    public FiscalYearsController(IFiscalService fiscalService) => _fiscalService = fiscalService;

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<FiscalYearDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FiscalYearDto>>> ListAsync()
    {
        return Ok(await _fiscalService.ListYearsAsync(RequestCancelled));
    }

    [HttpGet(ApiRoutes.Fiscal.YearById)]
    [ProducesResponseType(typeof(FiscalYearDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FiscalYearDto>> GetAsync(int id)
    {
        return Ok(await _fiscalService.GetYearAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.Admin)]
    [ProducesResponseType(typeof(FiscalYearDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<FiscalYearDto>> CreateAsync(CreateFiscalYearRequest request)
    {
        var created = await _fiscalService.CreateYearAsync(request, RequestCancelled);
        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpGet(ApiRoutes.Fiscal.PeriodsOfYear)]
    [ProducesResponseType(typeof(IReadOnlyList<FiscalPeriodDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<FiscalPeriodDto>>> ListPeriodsAsync(int id)
    {
        return Ok(await _fiscalService.ListPeriodsAsync(id, RequestCancelled));
    }
}

[Route(ApiRoutes.Fiscal.PeriodsController)]
public sealed class PeriodsController : ApiControllerBase
{
    private readonly IFiscalService _fiscalService;

    public PeriodsController(IFiscalService fiscalService) => _fiscalService = fiscalService;

    [HttpGet(ApiRoutes.Fiscal.Current)]
    [ProducesResponseType(typeof(FiscalPeriodDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<ActionResult<FiscalPeriodDto>> GetCurrentAsync()
    {
        var period = await _fiscalService.GetCurrentPeriodAsync(RequestCancelled);
        return period is null ? NoContent() : Ok(period);
    }

    /// <summary>Closing a period blocks all further posting into it (FR-CFG-003, BR-005).</summary>
    [HttpPost(ApiRoutes.Fiscal.Close)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(FiscalPeriodDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FiscalPeriodDto>> CloseAsync(int id)
    {
        return Ok(await _fiscalService.ClosePeriodAsync(id, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Fiscal.Reopen)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(FiscalPeriodDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<FiscalPeriodDto>> ReopenAsync(int id, ReopenPeriodRequest request)
    {
        return Ok(await _fiscalService.ReopenPeriodAsync(id, request, RequestCancelled));
    }
}
