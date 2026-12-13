using FinOps.Application.Modules.Parties;
using FinOps.Application.Modules.Parties.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Customers.Controller)]
public sealed class CustomersController : ApiControllerBase
{
    private readonly ICustomerService _customerService;

    public CustomersController(ICustomerService customerService)
    {
        _customerService = customerService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<CustomerListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<CustomerListItemDto>>> ListAsync([FromQuery] PartyListQuery query)
    {
        return Ok(await _customerService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Customers.Lookup)]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItem>>> LookupAsync([FromQuery] string? q)
    {
        return Ok(await _customerService.LookupAsync(q, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Customers.ById)]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CustomerDto>> GetAsync(int id)
    {
        return Ok(await _customerService.GetAsync(id, RequestCancelled));
    }

    /// <summary>Outstanding invoices, which is what the receipt allocation grid lists.</summary>
    [HttpGet(ApiRoutes.Customers.OpenInvoices)]
    [ProducesResponseType(typeof(IReadOnlyList<OpenDocumentDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<OpenDocumentDto>>> GetOpenInvoicesAsync(int id)
    {
        return Ok(await _customerService.GetOpenInvoicesAsync(id, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Customers.Balance)]
    [ProducesResponseType(typeof(PartyBalanceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<PartyBalanceDto>> GetBalanceAsync(int id)
    {
        return Ok(await _customerService.GetBalanceAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerDto>> CreateAsync(SaveCustomerRequest request)
    {
        var created = await _customerService.CreateAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Customers.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDto>> UpdateAsync(int id, SaveCustomerRequest request)
    {
        return Ok(await _customerService.UpdateAsync(id, request, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Customers.Activate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<CustomerDto>> ActivateAsync(int id)
    {
        return Ok(await _customerService.SetActiveAsync(id, isActive: true, RequestCancelled));
    }

    /// <summary>Refused while the customer still has open invoices.</summary>
    [HttpPost(ApiRoutes.Customers.Deactivate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CustomerDto>> DeactivateAsync(int id)
    {
        return Ok(await _customerService.SetActiveAsync(id, isActive: false, RequestCancelled));
    }
}
