namespace FinOps.Application.Modules.Payments.Dtos;

public sealed record PaymentAllocationDto(
    int Id,
    int VendorBillId,
    string BillNumber,
    DateOnly BillDate,
    DateOnly DueDate,
    decimal BillTotal,
    decimal BillOutstanding,
    decimal AllocatedAmount);

public sealed record PaymentListItemDto(
    int Id,
    string PaymentNumber,
    int VendorId,
    string VendorName,
    DateOnly PaymentDate,
    string BankAccountName,
    decimal Amount,
    PaymentStatus Status,
    string? CreatedByName);

public sealed record PaymentDetailDto(
    int Id,
    string PaymentNumber,
    int VendorId,
    string VendorCode,
    string VendorName,
    DateOnly PaymentDate,
    int FiscalPeriodId,
    string PeriodLabel,
    bool PeriodIsOpen,
    int BankAccountId,
    string BankAccountName,
    decimal Amount,
    PaymentStatus Status,
    int? JournalId,
    string? JournalNumber,
    string? Reference,
    string? Notes,
    string? RejectionReason,
    string? VoidReason,
    string? CreatedByName,
    DateTimeOffset CreatedAtUtc,
    string? SubmittedByName,
    DateTimeOffset? SubmittedAtUtc,
    string? ApprovedByName,
    DateTimeOffset? ApprovedAtUtc,
    string? PostedByName,
    DateTimeOffset? PostedAtUtc,
    string RowVersion,
    IReadOnlyList<PaymentAllocationDto> Allocations);

public sealed record PendingPaymentDto(
    int Id,
    string PaymentNumber,
    string VendorName,
    DateOnly PaymentDate,
    decimal Amount,
    string? SubmittedByName,
    DateTimeOffset? SubmittedAtUtc);

public sealed class PaymentListQuery : PagedQuery
{
    public int? VendorId { get; set; }

    public PaymentStatus? Status { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public string? Search { get; set; }
}

public sealed class PaymentAllocationRequest
{
    public int VendorBillId { get; set; }

    public decimal Amount { get; set; }
}

public sealed class SavePaymentRequest
{
    public int VendorId { get; set; }

    public DateOnly PaymentDate { get; set; }

    public int BankAccountId { get; set; }

    public string? Reference { get; set; }

    public string? Notes { get; set; }

    public string? RowVersion { get; set; }

    /// <summary>The bills this payment settles. The payment total is their sum.</summary>
    public IList<PaymentAllocationRequest> Allocations { get; set; } = new List<PaymentAllocationRequest>();
}
