namespace FinOps.Domain.Common;

/// <summary>
/// Shared behaviour of a document that is settled over time: a customer invoice or a vendor bill.
/// Both have the identical lifecycle and allocation arithmetic, so it is declared once here and
/// each derived type is mapped to its own table.
/// </summary>
public abstract class AllocatableDocument : AuditableEntity
{
    protected AllocatableDocument()
    {
    }

    protected AllocatableDocument(
        int companyId,
        string documentNumber,
        DateOnly documentDate,
        DateOnly dueDate,
        int fiscalPeriodId,
        string description,
        string? reference)
    {
        Guard.AgainstBrokenRule(dueDate < documentDate, ValidationMessages.DueDateBeforeInvoiceDate);

        CompanyId = companyId;
        DocumentNumber = Guard.AgainstNullOrWhiteSpace(documentNumber);
        DocumentDate = documentDate;
        DueDate = dueDate;
        FiscalPeriodId = fiscalPeriodId;
        Description = Guard.AgainstNullOrWhiteSpace(description);
        Reference = reference?.Trim();
        Status = DocumentStatus.Draft;
    }

    public int CompanyId { get; private set; }

    public string DocumentNumber { get; private set; } = string.Empty;

    public DateOnly DocumentDate { get; private set; }

    public DateOnly DueDate { get; private set; }

    public int FiscalPeriodId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string? Reference { get; private set; }

    public decimal TotalAmount { get; protected set; }

    public decimal AllocatedAmount { get; private set; }

    public DocumentStatus Status { get; private set; }

    /// <summary>The general ledger journal this document produced when it was posted.</summary>
    public int? JournalId { get; private set; }

    public string? VoidReason { get; private set; }

    /// <summary>What is still unsettled. Derived, so it can never disagree with the two amounts.</summary>
    public decimal OutstandingAmount
    {
        get { return MoneyPrecision.Round(TotalAmount - AllocatedAmount); }
    }

    public bool IsDraft
    {
        get { return Status == DocumentStatus.Draft; }
    }

    public bool IsVoided
    {
        get { return Status == DocumentStatus.Voided; }
    }

    public bool IsSettled
    {
        get { return Status == DocumentStatus.Paid; }
    }

    /// <summary>True once the document has reached the ledger and may no longer be edited.</summary>
    public bool IsPosted
    {
        get { return JournalId.HasValue; }
    }

    public bool IsOverdue(DateOnly asOfDate)
    {
        return OutstandingAmount > 0 && !IsDraft && !IsVoided && DueDate < asOfDate;
    }

    public void UpdateHeader(DateOnly documentDate, DateOnly dueDate, int fiscalPeriodId, string description, string? reference)
    {
        EnsureDraft();
        Guard.AgainstBrokenRule(dueDate < documentDate, ValidationMessages.DueDateBeforeInvoiceDate);

        DocumentDate = documentDate;
        DueDate = dueDate;
        FiscalPeriodId = fiscalPeriodId;
        Description = Guard.AgainstNullOrWhiteSpace(description);
        Reference = reference?.Trim();
    }

    /// <summary>Guard for every change: only a draft may be edited.</summary>
    public void EnsureDraft()
    {
        Guard.AgainstConflict(
            Status != DocumentStatus.Draft,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, DocumentNumber, Status));
    }

    /// <summary>
    /// Records that the document reached the ledger. Called once the posting journal has an
    /// identity, which is why the journal id arrives here rather than in the constructor.
    /// </summary>
    public void MarkPosted(int journalId)
    {
        EnsureDraft();
        Guard.AgainstBrokenRule(TotalAmount <= 0, ValidationMessages.For(ValidationMessages.GreaterThanZero, "Document total"));

        JournalId = journalId;
        Status = DocumentStatus.Issued;
    }

    /// <summary>
    /// Applies a settlement (BR-007). Allocation is a sub-ledger matching operation: it changes
    /// what is outstanding but produces no further ledger entry, because the control account was
    /// already moved when the document and the cash were posted.
    /// </summary>
    public void ApplyAllocation(decimal amount)
    {
        EnsurePostedAndOpen();
        AllocationRules.EnsureWithinOutstanding(AllocatedAmount, amount, TotalAmount, DocumentNumber);

        AllocatedAmount = MoneyPrecision.Round(AllocatedAmount + amount);
        RefreshSettlementStatus();
    }

    public void ReleaseAllocation(decimal amount)
    {
        Guard.AgainstBrokenRule(
            MoneyPrecision.Round(amount) > AllocatedAmount,
            "Releasing more than was allocated would leave a negative allocation.");

        AllocatedAmount = MoneyPrecision.Round(AllocatedAmount - amount);
        RefreshSettlementStatus();
    }

    /// <summary>
    /// Voids the document. Refused while settlements are attached: those must be released first,
    /// so the ledger and the sub-ledger cannot disagree.
    /// </summary>
    public void Void(string reason)
    {
        Guard.AgainstConflict(
            Status == DocumentStatus.Voided,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, DocumentNumber, Status));

        // Only a posted document is voided; a draft is deleted outright. The database agrees:
        // CK_CustomerInvoices_Posted requires any non-draft row to carry its journal.
        Guard.AgainstConflict(
            !IsPosted,
            ErrorMessages.For(ErrorMessages.DocumentNotPosted, DocumentNumber));

        Guard.AgainstBrokenRule(
            AllocatedAmount > 0,
            ErrorMessages.For(ErrorMessages.DocumentHasAllocations, DocumentNumber));

        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.RejectionReasonRequired);

        Status = DocumentStatus.Voided;
        VoidReason = reason.Trim();
    }

    protected void SetTotal(decimal total)
    {
        TotalAmount = MoneyPrecision.Round(Guard.AgainstNegative(total));
    }

    private void EnsurePostedAndOpen()
    {
        Guard.AgainstConflict(
            Status == DocumentStatus.Draft,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, DocumentNumber, Status));

        Guard.AgainstConflict(
            Status == DocumentStatus.Voided,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, DocumentNumber, Status));
    }

    private void RefreshSettlementStatus()
    {
        if (AllocatedAmount <= 0)
        {
            Status = DocumentStatus.Issued;
            return;
        }

        Status = OutstandingAmount <= 0 ? DocumentStatus.Paid : DocumentStatus.PartiallyPaid;
    }
}
