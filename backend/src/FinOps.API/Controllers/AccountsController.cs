using FinOps.Application.Modules.Accounts;
using FinOps.Application.Modules.Accounts.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.Accounts.Controller)]
public sealed class AccountsController : ApiControllerBase
{
    private readonly IChartOfAccountService _accountService;

    public AccountsController(IChartOfAccountService accountService)
    {
        _accountService = accountService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<AccountListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<AccountListItemDto>>> ListAsync([FromQuery] AccountListQuery query)
    {
        return Ok(await _accountService.ListAsync(query, RequestCancelled));
    }


    [HttpGet(ApiRoutes.Accounts.Lookup)]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItem>>> LookupAsync([FromQuery] string? q,[FromQuery] AccountType? type)
    { 
        return Ok(await _accountService.LookupAsync(q, type, RequestCancelled));
    }

    [HttpGet(ApiRoutes.Accounts.ById)]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AccountDto>> GetAsync(int id)
    { 
        return Ok(await _accountService.GetAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountDto>> CreateAsync(CreateAccountRequest request)
    {
        var created = await _accountService.CreateAsync(request, RequestCancelled);
        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.Accounts.ById)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDto>> UpdateAsync(int id, UpdateAccountRequest request)
    {
        return Ok(await _accountService.UpdateAsync(id, request, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Accounts.Activate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<AccountDto>> ActivateAsync(int id)
    {

       return Ok(await _accountService.SetActiveAsync(id, isActive: true, RequestCancelled));
    }

    [HttpPost(ApiRoutes.Accounts.Deactivate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(AccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AccountDto>> DeactivateAsync(int id)
    {
       return Ok(await _accountService.SetActiveAsync(id, isActive: false, RequestCancelled));
    }
}
