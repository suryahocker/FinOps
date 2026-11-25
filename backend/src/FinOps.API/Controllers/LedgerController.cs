using FinOps.Application.Modules.Ledger;
using FinOps.Application.Modules.Ledger.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace FinOps.API.Controllers;

[Route(ApiRoutes.GeneralLedger.Controller)]
public sealed class GeneralLedgerController : ApiControllerBase
{
    private readonly IGeneralLedgerService _generalLedgerService;

    public GeneralLedgerController(IGeneralLedgerService generalLedgerService) =>
        _generalLedgerService = generalLedgerService;

    [HttpGet]
    [ProducesResponseType(typeof(LedgerResultDto), StatusCodes.Status200OK)]
    public async Task<ActionResult<LedgerResultDto>> GetAccountLedgerAsync([FromQuery] LedgerQuery query)
    {
        return Ok(await _generalLedgerService.GetAccountLedgerAsync(query, RequestCancelled));
    }

    /// <summary>
    /// The journal-line projection behind the dashboard's recent activity panel (decision Q-08).
    /// </summary>
    [HttpGet(ApiRoutes.GeneralLedger.Transactions)]
    [ProducesResponseType(typeof(PagedResult<LedgerTransactionDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedResult<LedgerTransactionDto>>> ListTransactionsAsync(
        [FromQuery] LedgerTransactionQuery query)
    {
        return Ok(await _generalLedgerService.ListTransactionsAsync(query, RequestCancelled));
    }
}
