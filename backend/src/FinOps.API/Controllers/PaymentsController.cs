using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Payments;
using FinOps.Application.Modules.Payments.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>
/// Outgoing payments. Money leaving the company travels the same maker-checker path as a
/// journal: each transition is its own endpoint with its own authorization.
/// </summary>
[Route(ApiRoutes.Payments.Controller)]
public sealed class PaymentsController : ApiControllerBase
{
    private readonly IPaymentService _paymentService;

    public PaymentsController(IPaymentService paymentService)
    {
        _paymentService = paymentService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<PaymentListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<PaymentListItemDto>>> ListAsync([FromQuery] PaymentListQuery query)
    {
        return Ok(await _paymentService.ListAsync(query, RequestCancelled));
    }

    /// <summary>The caller's approval queue, with their own submissions excluded server-side.</summary>
    [HttpGet(ApiRoutes.Payments.Pending)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(IReadOnlyList<PendingPaymentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PendingPaymentDto>>> ListPendingAsync()
    {
        return Ok(await _paymentService.ListPendingApprovalsAsync(RequestCancelled));
    }

    [HttpGet(ApiRoutes.Payments.ById)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PaymentDetailDto>> GetAsync(int id)
    {
        return Ok(await _paymentService.GetAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<PaymentDetailDto>> CreateAsync(SavePaymentRequest request)
    {
        var created = await _paymentService.CreateDraftAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Payments.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<PaymentDetailDto>> UpdateAsync(int id, SavePaymentRequest request)
    {
        return Ok(await _paymentService.UpdateDraftAsync(id, request, RequestCancelled));
    }

    [HttpDelete(ApiRoutes.Payments.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(int id, [FromQuery] string? rowVersion)
    {
        await _paymentService.DeleteDraftAsync(id, rowVersion, RequestCancelled);

        return NoContent();
    }

    [HttpPost(ApiRoutes.Payments.Submit)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentDetailDto>> SubmitAsync(int id, DocumentCommandRequest? request)
    {
        return Ok(await _paymentService.SubmitAsync(id, request?.RowVersion, RequestCancelled));
    }

    /// <summary>BR-003: refused with 403 when the caller prepared or submitted the payment.</summary>
    [HttpPost(ApiRoutes.Payments.Approve)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<PaymentDetailDto>> ApproveAsync(int id, DocumentCommandRequest? request)
    {
        return Ok(await _paymentService.ApproveAsync(id, request?.RowVersion, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Payments.Reject)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentDetailDto>> RejectAsync(int id, RejectRequest request)
    {
        return Ok(await _paymentService.RejectAsync(id, request, RequestCancelled));
    }

    /// <summary>Releases the money: posts the ledger entry and settles the allocated bills.</summary>
    [HttpPost(ApiRoutes.Payments.Post)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentDetailDto>> PostAsync(int id, DocumentCommandRequest? request)
    {
        return Ok(await _paymentService.PostAsync(id, request?.RowVersion, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Payments.Void)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(PaymentDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PaymentDetailDto>> VoidAsync(int id, VoidRequest request)
    {
        return Ok(await _paymentService.VoidAsync(id, request, RequestCancelled));
    }
}
