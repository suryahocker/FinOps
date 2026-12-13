using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Receipts;
using FinOps.Application.Modules.Receipts.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>
/// Customer receipts. Recording one posts it immediately; allocating it to invoices afterwards
/// moves what is outstanding without producing a further ledger entry.
/// </summary>
[Route(ApiRoutes.Receipts.Controller)]
public sealed class ReceiptsController : ApiControllerBase
{
    private readonly IReceiptService _receiptService;

    public ReceiptsController(IReceiptService receiptService)
    {
        _receiptService = receiptService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<ReceiptListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<ReceiptListItemDto>>> ListAsync([FromQuery] ReceiptListQuery query)
    {
        return Ok(await _receiptService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Receipts.ById)]
    [ProducesResponseType(typeof(ReceiptDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ReceiptDetailDto>> GetAsync(int id)
    {
        return Ok(await _receiptService.GetAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(ReceiptDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ReceiptDetailDto>> RecordAsync(RecordReceiptRequest request)
    {
        var created = await _receiptService.RecordAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    /// <summary>Matches part of the receipt to one outstanding invoice.</summary>
    [HttpPost(ApiRoutes.Receipts.Allocations)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(ReceiptDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ReceiptDetailDto>> AllocateAsync(int id, ReceiptAllocationRequest request)
    {
        return Ok(await _receiptService.AllocateAsync(id, request, RequestCancelled));
    }

    [HttpDelete(ApiRoutes.Receipts.AllocationById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(ReceiptDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<ReceiptDetailDto>> RemoveAllocationAsync(int id, int allocationId)
    {
        return Ok(await _receiptService.RemoveAllocationAsync(id, allocationId, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Receipts.Void)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(ReceiptDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ReceiptDetailDto>> VoidAsync(int id, VoidRequest request)
    {
        return Ok(await _receiptService.VoidAsync(id, request, RequestCancelled));
    }
}
