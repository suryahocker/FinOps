using FinOps.Application.Modules.Ledger.Dtos;

namespace FinOps.Application.Modules.Ledger;

public interface IGeneralLedgerService
{
    Task<LedgerResultDto> GetAccountLedgerAsync(LedgerQuery query, CancellationToken cancellationToken);

    Task<PagedResult<LedgerTransactionDto>> ListTransactionsAsync(
        LedgerTransactionQuery query,
        CancellationToken cancellationToken);
}
