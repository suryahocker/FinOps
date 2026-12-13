using FinOps.Application.Modules.Bills;
using FinOps.Application.Modules.Bills.Dtos;
using FinOps.Application.Modules.Documents.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>Vendor bills. The payables mirror of the invoice endpoints.</summary>
[Route(ApiRoutes.Bills.Controller)]
public sealed class BillsController : ApiControllerBase
{
    private readonly IBillService _billService;

    public BillsController(IBillService billService)
    {
        _billService = billService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BillListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BillListItemDto>>> ListAsync([FromQuery] BillListQuery query)
    {
        return Ok(await _billService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Bills.ById)]
    [ProducesResponseType(typeof(BillDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BillDetailDto>> GetAsync(int id)
    {
        return Ok(await _billService.GetAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(BillDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BillDetailDto>> CreateAsync(SaveBillRequest request)
    {
        var created = await _billService.CreateDraftAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Bills.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(BillDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BillDetailDto>> UpdateAsync(int id, SaveBillRequest request)
    {
        return Ok(await _billService.UpdateDraftAsync(id, request, RequestCancelled));
    }

    [HttpDelete(ApiRoutes.Bills.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(int id, [FromQuery] string? rowVersion)
    {
        await _billService.DeleteDraftAsync(id, rowVersion, RequestCancelled);

        return NoContent();
    }

    /// <summary>Posts debit the expense account on each line and credit Accounts Payable.</summary>
    [HttpPost(ApiRoutes.Bills.Receive)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(BillDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BillDetailDto>> ReceiveAsync(int id, DocumentCommandRequest? request)
    {
        return Ok(await _billService.ReceiveAsync(id, request?.RowVersion, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Bills.Void)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(BillDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BillDetailDto>> VoidAsync(int id, VoidRequest request)
    {
        return Ok(await _billService.VoidAsync(id, request, RequestCancelled));
    }
}
