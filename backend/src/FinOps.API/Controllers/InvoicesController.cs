using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Invoices;
using FinOps.Application.Modules.Invoices.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>
/// Customer invoices. A draft is editable; issuing it posts to the ledger and locks it, after
/// which only a reversal-backed void can undo it.
/// </summary>
[Route(ApiRoutes.Invoices.Controller)]
public sealed class InvoicesController : ApiControllerBase
{
    private readonly IInvoiceService _invoiceService;

    public InvoicesController(IInvoiceService invoiceService)
    {
        _invoiceService = invoiceService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<InvoiceListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<InvoiceListItemDto>>> ListAsync([FromQuery] InvoiceListQuery query)
    {
        return Ok(await _invoiceService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Invoices.ById)]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<InvoiceDetailDto>> GetAsync(int id)
    {
        return Ok(await _invoiceService.GetAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<InvoiceDetailDto>> CreateAsync(SaveInvoiceRequest request)
    {
        var created = await _invoiceService.CreateDraftAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Invoices.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvoiceDetailDto>> UpdateAsync(int id, SaveInvoiceRequest request)
    {
        return Ok(await _invoiceService.UpdateDraftAsync(id, request, RequestCancelled));
    }

    [HttpDelete(ApiRoutes.Invoices.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(int id, [FromQuery] string? rowVersion)
    {
        await _invoiceService.DeleteDraftAsync(id, rowVersion, RequestCancelled);

        return NoContent();
    }

    /// <summary>Posts debit Accounts Receivable and credit the revenue account on each line.</summary>
    [HttpPost(ApiRoutes.Invoices.Issue)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<InvoiceDetailDto>> IssueAsync(int id, DocumentCommandRequest? request)
    {
        return Ok(await _invoiceService.IssueAsync(id, request?.RowVersion, RequestCancelled));
    }

    /// <summary>Reverses the posting journal. Refused while receipts are allocated to it.</summary>
    [HttpPost(ApiRoutes.Invoices.Void)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(InvoiceDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<InvoiceDetailDto>> VoidAsync(int id, VoidRequest request)
    {
        return Ok(await _invoiceService.VoidAsync(id, request, RequestCancelled));
    }
}
