using FinOps.Application.Modules.Parties;
using FinOps.Application.Modules.Parties.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Vendors.Controller)]
public sealed class VendorsController : ApiControllerBase
{
    private readonly IVendorService _vendorService;

    public VendorsController(IVendorService vendorService)
    {
        _vendorService = vendorService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<VendorListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<VendorListItemDto>>> ListAsync([FromQuery] PartyListQuery query)
    {
        return Ok(await _vendorService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Vendors.Lookup)]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItem>>> LookupAsync([FromQuery] string? q)
    {
        return Ok(await _vendorService.LookupAsync(q, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Vendors.ById)]
    [ProducesResponseType(typeof(VendorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VendorDto>> GetAsync(int id)
    {
        return Ok(await _vendorService.GetAsync(id, RequestCancelled));
    }

    /// <summary>Outstanding bills, which is what the payment allocation grid lists.</summary>
    [HttpGet(ApiRoutes.Vendors.OpenBills)]
    [ProducesResponseType(typeof(IReadOnlyList<OpenDocumentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OpenDocumentDto>>> GetOpenBillsAsync(int id)
    {
        return Ok(await _vendorService.GetOpenBillsAsync(id, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Vendors.Balance)]
    [ProducesResponseType(typeof(PartyBalanceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PartyBalanceDto>> GetBalanceAsync(int id)
    {
        return Ok(await _vendorService.GetBalanceAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(VendorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VendorDto>> CreateAsync(SaveVendorRequest request)
    {
        var created = await _vendorService.CreateAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Vendors.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(VendorDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<VendorDto>> UpdateAsync(int id, SaveVendorRequest request)
    {
        return Ok(await _vendorService.UpdateAsync(id, request, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Vendors.Activate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(VendorDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<VendorDto>> ActivateAsync(int id)
    {
        return Ok(await _vendorService.SetActiveAsync(id, isActive: true, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Vendors.Deactivate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(VendorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VendorDto>> DeactivateAsync(int id)
    {
        return Ok(await _vendorService.SetActiveAsync(id, isActive: false, RequestCancelled));
    }
}
