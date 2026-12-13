using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Receipts.Dtos;

namespace FinOps.Application.Modules.Receipts;

public interface IReceiptService
{
    Task<PagedResult<ReceiptListItemDto>> ListAsync(ReceiptListQuery query, CancellationToken cancellationToken);

    Task<ReceiptDetailDto> GetAsync(int receiptId, CancellationToken cancellationToken);

    /// <summary>
    /// Records and posts the receipt in one operation: debit the bank account, credit Accounts
    /// Receivable, and apply any allocations supplied, all inside one transaction.
    /// </summary>
    Task<ReceiptDetailDto> RecordAsync(RecordReceiptRequest request, CancellationToken cancellationToken);

    Task<ReceiptDetailDto> AllocateAsync(
        int receiptId,
        ReceiptAllocationRequest request,
        CancellationToken cancellationToken);

    Task<ReceiptDetailDto> RemoveAllocationAsync(
        int receiptId,
        int allocationId,
        CancellationToken cancellationToken);

    Task<ReceiptDetailDto> VoidAsync(int receiptId, VoidRequest request, CancellationToken cancellationToken);
}
