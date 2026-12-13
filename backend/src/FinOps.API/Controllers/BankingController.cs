using FinOps.Application.Modules.Banking;
using FinOps.Application.Modules.Banking.Dtos;
using FinOps.Application.Modules.Documents.Dtos;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.BankAccounts.Controller)]
public sealed class BankAccountsController : ApiControllerBase
{
    private readonly IBankAccountService _bankAccountService;

    public BankAccountsController(IBankAccountService bankAccountService)
    {
        _bankAccountService = bankAccountService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BankAccountListItemDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BankAccountListItemDto>>> ListAsync(
        [FromQuery] BankAccountListQuery query)
    {
        return Ok(await _bankAccountService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.BankAccounts.Lookup)]
    [ProducesResponseType(typeof(IReadOnlyList<LookupItem>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<LookupItem>>> LookupAsync([FromQuery] string? q)
    {
        return Ok(await _bankAccountService.LookupAsync(q, RequestCancelled));
    }

    [HttpGet(ApiRoutes.BankAccounts.ById)]
    [ProducesResponseType(typeof(BankAccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankAccountDto>> GetAsync(int id)
    {
        return Ok(await _bankAccountService.GetAsync(id, RequestCancelled));
    }

    /// <summary>Read from the ledger account the bank account posts through.</summary>
    [HttpGet(ApiRoutes.BankAccounts.Balance)]
    [ProducesResponseType(typeof(BankBalanceDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BankBalanceDto>> GetBalanceAsync(int id)
    {
        return Ok(await _bankAccountService.GetBalanceAsync(id, RequestCancelled));
    }

    [HttpPost]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(BankAccountDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BankAccountDto>> CreateAsync(SaveBankAccountRequest request)
    {
        var created = await _bankAccountService.CreateAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPut(ApiRoutes.BankAccounts.ById)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(BankAccountDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BankAccountDto>> UpdateAsync(int id, SaveBankAccountRequest request)
    {
        return Ok(await _bankAccountService.UpdateAsync(id, request, RequestCancelled));
    }

    [HttpPost(ApiRoutes.BankAccounts.Activate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(BankAccountDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BankAccountDto>> ActivateAsync(int id)
    {
        return Ok(await _bankAccountService.SetActiveAsync(id, isActive: true, RequestCancelled));
    }

    [HttpPost(ApiRoutes.BankAccounts.Deactivate)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(BankAccountDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<BankAccountDto>> DeactivateAsync(int id)
    {
        return Ok(await _bankAccountService.SetActiveAsync(id, isActive: false, RequestCancelled));
    }
}

/// <summary>Cash movements recorded directly against a bank account.</summary>
[Route(ApiRoutes.BankTransactions.Controller)]
public sealed class BankTransactionsController : ApiControllerBase
{
    private readonly IBankTransactionService _bankTransactionService;

    public BankTransactionsController(IBankTransactionService bankTransactionService)
    {
        _bankTransactionService = bankTransactionService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<BankTransactionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<BankTransactionDto>>> ListAsync(
        [FromQuery] BankTransactionListQuery query)
    {
        return Ok(await _bankTransactionService.ListAsync(query, RequestCancelled));
    }

    [HttpGet(ApiRoutes.BankTransactions.ById)]
    [ProducesResponseType(typeof(BankTransactionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BankTransactionDto>> GetAsync(int id)
    {
        return Ok(await _bankTransactionService.GetAsync(id, RequestCancelled));
    }

    /// <summary>Records and posts a deposit or a withdrawal.</summary>
    [HttpPost]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(BankTransactionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BankTransactionDto>> RecordAsync(RecordBankMovementRequest request)
    {
        var created = await _bankTransactionService.RecordMovementAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    /// <summary>Records and posts a transfer between two bank accounts.</summary>
    [HttpPost(ApiRoutes.BankTransactions.Transfer)]
    [Authorize(Roles = ApplicationRoles.DataEntry)]
    [ProducesResponseType(typeof(BankTransactionDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<BankTransactionDto>> TransferAsync(RecordBankTransferRequest request)
    {
        var created = await _bankTransactionService.RecordTransferAsync(request, RequestCancelled);

        return CreatedAtAction(nameof(GetAsync), new { id = created.Id }, created);
    }

    [HttpPost(ApiRoutes.BankTransactions.Void)]
    [Authorize(Roles = ApplicationRoles.Controller)]
    [ProducesResponseType(typeof(BankTransactionDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<BankTransactionDto>> VoidAsync(int id, VoidRequest request)
    {
        return Ok(await _bankTransactionService.VoidAsync(id, request, RequestCancelled));
    }
}
