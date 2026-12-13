using FinOps.Domain.Banking;
using FinOps.Domain.Common;

namespace FinOps.Domain.Receivables;

/// <summary>
/// Customer cash received (FR-AR-003). A receipt is posted the moment it is recorded: debit the
/// bank account, credit Accounts Receivable. Allocating it to invoices afterwards is a
/// sub-ledger matching operation and produces no further ledger entry.
/// </summary>
public sealed class Receipt : AuditableEntity, IAggregateRoot
{
    private readonly List<ReceiptAllocation> _allocations = new();

    private Receipt()
    {
    }

    private Receipt(
        int companyId,
        int customerId,
        string receiptNumber,
        DateOnly receiptDate,
        int fiscalPeriodId,
        int bankAccountId,
        decimal amount,
        string? reference,
        string? notes)
    {
        Guard.AgainstBrokenRule(
            amount <= 0,
            ValidationMessages.For(ValidationMessages.GreaterThanZero, "Receipt amount"));

        CompanyId = companyId;
        CustomerId = customerId;
        ReceiptNumber = Guard.AgainstNullOrWhiteSpace(receiptNumber);
        ReceiptDate = receiptDate;
        FiscalPeriodId = fiscalPeriodId;
        BankAccountId = bankAccountId;
        Amount = MoneyPrecision.Round(amount);
        Reference = reference?.Trim();
        Notes = notes?.Trim();
        Status = PostingStatus.Posted;
    }

    public int CompanyId { get; private set; }

    public int CustomerId { get; private set; }

    public Customer? Customer { get; private set; }

    public string ReceiptNumber { get; private set; } = string.Empty;

    public DateOnly ReceiptDate { get; private set; }

    public int FiscalPeriodId { get; private set; }

    public int BankAccountId { get; private set; }

    public BankAccount? BankAccount { get; private set; }

    public decimal Amount { get; private set; }

    public decimal AllocatedAmount { get; private set; }

    public PostingStatus Status { get; private set; }

    public int? JournalId { get; private set; }

    public string? Reference { get; private set; }

    public string? Notes { get; private set; }

    public string? VoidReason { get; private set; }

    public IReadOnlyList<ReceiptAllocation> Allocations
    {
        get { return _allocations.AsReadOnly(); }
    }

    /// <summary>Cash received but not yet matched to an invoice.</summary>
    public decimal UnallocatedAmount
    {
        get { return MoneyPrecision.Round(Amount - AllocatedAmount); }
    }

    public bool IsVoided
    {
        get { return Status == PostingStatus.Voided; }
    }

    public static Receipt Create(
        int companyId,
        int customerId,
        string receiptNumber,
        DateOnly receiptDate,
        int fiscalPeriodId,
        int bankAccountId,
        decimal amount,
        string? reference,
        string? notes)
    {
        return new Receipt(
            companyId,
            customerId,
            receiptNumber,
            receiptDate,
            fiscalPeriodId,
            bankAccountId,
            amount,
            reference,
            notes);
    }

    public void MarkPosted(int journalId)
    {
        JournalId = journalId;
    }

    /// <summary>
    /// Matches part of this receipt to an invoice. Both sides are checked: the receipt must still
    /// hold unallocated cash, and the invoice must still be outstanding.
    /// </summary>
    public ReceiptAllocation Allocate(CustomerInvoice invoice, decimal amount)
    {
        Guard.AgainstNull(invoice);
        EnsureOpen();

        Guard.AgainstBrokenRule(
            invoice.CustomerId != CustomerId,
            "A receipt can only be allocated to invoices belonging to the same customer.");

        Guard.AgainstConflict(
            _allocations.Any(allocation => allocation.CustomerInvoiceId == invoice.Id),
            $"This receipt is already allocated to {invoice.DocumentNumber}. Change the existing allocation instead.");

        AllocationRules.EnsureWithinUnallocated(AllocatedAmount, amount, Amount);

        // The invoice applies its own limit, so neither side can be over-allocated.
        invoice.ApplyAllocation(amount);

        var allocation = new ReceiptAllocation(invoice.Id, amount);
        _allocations.Add(allocation);
        AllocatedAmount = MoneyPrecision.Round(AllocatedAmount + allocation.AllocatedAmount);

        return allocation;
    }

    /// <summary>Releases a match, returning the amount to both the receipt and the invoice.</summary>
    public void RemoveAllocation(ReceiptAllocation allocation, CustomerInvoice invoice)
    {
        Guard.AgainstNull(allocation);
        Guard.AgainstNull(invoice);
        EnsureOpen();

        Guard.AgainstBrokenRule(
            !_allocations.Contains(allocation),
            "That allocation does not belong to this receipt.");

        invoice.ReleaseAllocation(allocation.AllocatedAmount);
        AllocatedAmount = MoneyPrecision.Round(AllocatedAmount - allocation.AllocatedAmount);
        _allocations.Remove(allocation);
    }

    /// <summary>
    /// Voids the receipt. Refused while allocations remain attached, so the ledger reversal can
    /// never leave an invoice showing a settlement that no longer exists.
    /// </summary>
    public void Void(string reason)
    {
        EnsureOpen();

        Guard.AgainstBrokenRule(
            AllocatedAmount > 0,
            ErrorMessages.For(ErrorMessages.DocumentHasAllocations, ReceiptNumber));

        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.RejectionReasonRequired);

        Status = PostingStatus.Voided;
        VoidReason = reason.Trim();
    }

    private void EnsureOpen()
    {
        Guard.AgainstConflict(
            Status == PostingStatus.Voided,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, ReceiptNumber, Status));
    }
}
