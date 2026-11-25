using FinOps.Application.Modules.Journals;
using FinOps.Application.Modules.Journals.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

/// <summary>
/// Journal lifecycle. Each state transition is its own command endpoint with its own
/// authorization, so a status can never be changed by a plain update.
/// </summary>
[Route(ApiRoutes.Journals.Controller)]
public sealed class JournalsController : ApiControllerBase
{
    private readonly IJournalService _journalService;

    public JournalsController(IJournalService journalService) => _journalService = journalService;

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<JournalListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<JournalListItemDto>>> ListAsync(
        [FromQuery] JournalListQuery query)
    {
        return Ok(await _journalService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Journals.ById)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JournalDetailDto>> GetAsync(int id)
    {
        return Ok(await _journalService.GetAsync(id, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Journals.Audit)]
    [ProducesResponseType(typeof(IReadOnlyList<JournalAuditEntryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<JournalAuditEntryDto>>> GetAuditAsync(int id)
    {
        return Ok(await _journalService.GetAuditTrailAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<JournalDetailDto>> CreateAsync(SaveJournalRequest request)
    {
        var created = await _journalService.CreateDraftAsync(request, RequestCancelled);
        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Journals.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<JournalDetailDto>> UpdateAsync(int id, SaveJournalRequest request)
    {
        return Ok(await _journalService.UpdateDraftAsync(id, request, RequestCancelled));
    }

    [HttpDelete(ApiRoutes.Journals.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> DeleteAsync(int id, [FromQuery] string? rowVersion)
    {
        await _journalService.DeleteDraftAsync(id, rowVersion, RequestCancelled);
        return NoContent();
    }

    [HttpPost(ApiRoutes.Journals.Submit)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<JournalDetailDto>> SubmitAsync(int id, JournalCommandRequest? request)
    {
        return Ok(await _journalService.SubmitAsync(id, request?.RowVersion, RequestCancelled));
    }

    /// <summary>BR-003: refused with 403 when the caller created or submitted the journal.</summary>
    [HttpPost(ApiRoutes.Journals.Approve)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<JournalDetailDto>> ApproveAsync(int id, JournalCommandRequest? request)
    {
        return Ok(await _journalService.ApproveAsync(id, request?.RowVersion, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Journals.Reject)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<JournalDetailDto>> RejectAsync(int id, RejectJournalRequest request)
    {
        return Ok(await _journalService.RejectAsync(id, request, RequestCancelled));
    }

    /// <summary>BR-005: refused when the journal's period is closed.</summary>
    [HttpPost(ApiRoutes.Journals.Post)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<JournalDetailDto>> PostAsync(int id, JournalCommandRequest? request)
    {
        return Ok(await _journalService.PostAsync(id, request?.RowVersion, RequestCancelled));
    }

    /// <summary>BR-004: returns the new reversal journal, not the original.</summary>
    [HttpPost(ApiRoutes.Journals.Reverse)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(JournalDetailDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<JournalDetailDto>> ReverseAsync(int id, ReverseJournalRequest request)
    {
        return Ok(await _journalService.ReverseAsync(id, request, RequestCancelled));
    }
}

[Route(ApiRoutes.Approvals.Controller)]
[Authorize(Roles = ApplicationRoles.Controller)]
public sealed class ApprovalsController : ApiControllerBase
{
    private readonly IJournalService _journalService;

    public ApprovalsController(IJournalService journalService) => _journalService = journalService;

    /// <summary>
    /// The caller's approval queue. Items they created or submitted are excluded server-side, so
    /// the queue never offers an action the server would refuse.
    /// </summary>
    [HttpGet(ApiRoutes.Approvals.Pending)]
    [ProducesResponseType(typeof(IReadOnlyList<PendingApprovalDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<PendingApprovalDto>>> ListPendingAsync()
    {
        return Ok(await _journalService.ListPendingApprovalsAsync(RequestCancelled));
    }

    [HttpGet(ApiRoutes.Approvals.Count)]
    [ProducesResponseType(typeof(int), StatusCodes.Status200OK)]
    public async Task<ActionResult<int>> CountPendingAsync()
    {
        return Ok(await _journalService.CountPendingApprovalsAsync(RequestCancelled));
    }
}
