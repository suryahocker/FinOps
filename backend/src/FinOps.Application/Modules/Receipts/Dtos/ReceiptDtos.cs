namespace FinOps.Application.Modules.Receipts.Dtos;

public sealed record ReceiptAllocationDto(
    int Id,
    int CustomerInvoiceId,
    string InvoiceNumber,
    DateOnly InvoiceDate,
    DateOnly DueDate,
    decimal InvoiceTotal,
    decimal AllocatedAmount);

public sealed record ReceiptListItemDto(
    int Id,
    string ReceiptNumber,
    int CustomerId,
    string CustomerName,
    DateOnly ReceiptDate,
    string BankAccountName,
    decimal Amount,
    decimal AllocatedAmount,
    decimal UnallocatedAmount,
    PostingStatus Status);

public sealed record ReceiptDetailDto(
    int Id,
    string ReceiptNumber,
    int CustomerId,
    string CustomerCode,
    string CustomerName,
    DateOnly ReceiptDate,
    int FiscalPeriodId,
    int BankAccountId,
    string BankAccountName,
    decimal Amount,
    decimal AllocatedAmount,
    decimal UnallocatedAmount,
    PostingStatus Status,
    int? JournalId,
    string? JournalNumber,
    string? Reference,
    string? Notes,
    string? VoidReason,
    string? CreatedByName,
    DateTimeOffset CreatedAtUtc,
    string RowVersion,
    IReadOnlyList<ReceiptAllocationDto> Allocations);

public sealed class ReceiptListQuery : PagedQuery
{
    public int? CustomerId { get; set; }

    public PostingStatus? Status { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public bool UnallocatedOnly { get; set; }

    public string? Search { get; set; }
}

/// <summary>One invoice this receipt settles, supplied when the receipt is recorded.</summary>
public sealed class ReceiptAllocationRequest
{
    public int CustomerInvoiceId { get; set; }

    public decimal Amount { get; set; }
}

public sealed class RecordReceiptRequest
{
    public int CustomerId { get; set; }

    public DateOnly ReceiptDate { get; set; }

    public int BankAccountId { get; set; }

    public decimal Amount { get; set; }

    public string? Reference { get; set; }

    public string? Notes { get; set; }

    /// <summary>
    /// Optional. Cash can be recorded first and matched to invoices later, which is why an empty
    /// list is valid.
    /// </summary>
    public IList<ReceiptAllocationRequest> Allocations { get; set; } = new List<ReceiptAllocationRequest>();
}
