using FinOps.Application.Modules.Banking.Dtos;
using FinOps.Application.Modules.Documents.Dtos;

namespace FinOps.Application.Modules.Banking;

public interface IBankTransactionService
{
    Task<PagedResult<BankTransactionDto>> ListAsync(
        BankTransactionListQuery query,
        CancellationToken cancellationToken);

    Task<BankTransactionDto> GetAsync(int transactionId, CancellationToken cancellationToken);

    /// <summary>Records and posts a deposit or a withdrawal against a ledger account.</summary>
    Task<BankTransactionDto> RecordMovementAsync(
        RecordBankMovementRequest request,
        CancellationToken cancellationToken);

    /// <summary>Records and posts a transfer between two bank accounts.</summary>
    Task<BankTransactionDto> RecordTransferAsync(
        RecordBankTransferRequest request,
        CancellationToken cancellationToken);

    Task<BankTransactionDto> VoidAsync(
        int transactionId,
        VoidRequest request,
        CancellationToken cancellationToken);
}
