using FinOps.Domain.Accounting;
using FinOps.Domain.Banking;
using FinOps.Domain.Common;
using FinOps.Domain.Organization;

namespace FinOps.Domain.Payables;

/// <summary>
/// An outgoing payment (FR-AP-003). Money leaving the company is a control action, so a payment
/// travels the same maker-checker path as a journal: the user who prepared or submitted it can
/// never approve it. Posting debits Accounts Payable and credits the bank account.
/// </summary>
public sealed class Payment : AuditableEntity, IAggregateRoot
{
    private readonly List<PaymentAllocation> _allocations = new();

    private Payment()
    {
    }

    private Payment(
        int companyId,
        int vendorId,
        string paymentNumber,
        DateOnly paymentDate,
        int fiscalPeriodId,
        int bankAccountId,
        string? reference,
        string? notes)
    {
        CompanyId = companyId;
        VendorId = vendorId;
        PaymentNumber = Guard.AgainstNullOrWhiteSpace(paymentNumber);
        PaymentDate = paymentDate;
        FiscalPeriodId = fiscalPeriodId;
        BankAccountId = bankAccountId;
        Reference = reference?.Trim();
        Notes = notes?.Trim();
        Status = PaymentStatus.Draft;
    }

    public int CompanyId { get; private set; }

    public int VendorId { get; private set; }

    public Vendor? Vendor { get; private set; }

    public string PaymentNumber { get; private set; } = string.Empty;

    public DateOnly PaymentDate { get; private set; }

    public int FiscalPeriodId { get; private set; }

    public FiscalPeriod? FiscalPeriod { get; private set; }

    public int BankAccountId { get; private set; }

    public BankAccount? BankAccount { get; private set; }

    /// <summary>The payment total, which is always the sum of its allocations.</summary>
    public decimal Amount { get; private set; }

    public PaymentStatus Status { get; private set; }

    public int? JournalId { get; private set; }

    public string? Reference { get; private set; }

    public string? Notes { get; private set; }

    public string? RejectionReason { get; private set; }

    public string? VoidReason { get; private set; }

    public string? SubmittedBy { get; private set; }

    public DateTimeOffset? SubmittedAtUtc { get; private set; }

    public string? ApprovedBy { get; private set; }

    public DateTimeOffset? ApprovedAtUtc { get; private set; }

    public string? PostedBy { get; private set; }

    public DateTimeOffset? PostedAtUtc { get; private set; }

    public IReadOnlyList<PaymentAllocation> Allocations
    {
        get { return _allocations.AsReadOnly(); }
    }

    public bool IsDraft
    {
        get { return Status == PaymentStatus.Draft; }
    }

    public bool IsPosted
    {
        get { return Status == PaymentStatus.Posted; }
    }

    public static Payment CreateDraft(
        int companyId,
        int vendorId,
        string paymentNumber,
        DateOnly paymentDate,
        int fiscalPeriodId,
        int bankAccountId,
        string? reference,
        string? notes)
    {
        return new Payment(
            companyId,
            vendorId,
            paymentNumber,
            paymentDate,
            fiscalPeriodId,
            bankAccountId,
            reference,
            notes);
    }

    public void UpdateHeader(DateOnly paymentDate, int fiscalPeriodId, int bankAccountId, string? reference, string? notes)
    {
        EnsureDraft();

        PaymentDate = paymentDate;
        FiscalPeriodId = fiscalPeriodId;
        BankAccountId = bankAccountId;
        Reference = reference?.Trim();
        Notes = notes?.Trim();
    }

    /// <summary>
    /// Replaces the allocation set while the payment is still a draft. Each bill applies its own
    /// outstanding limit, and the payment total is the sum of what was allocated.
    /// </summary>
    public void ReplaceAllocations(IEnumerable<(VendorBill Bill, decimal Amount)> allocations)
    {
        EnsureDraft();
        Guard.AgainstNull(allocations);

        var requested = allocations.ToList();
        Guard.AgainstBrokenRule(requested.Count == 0, "A payment requires at least one bill allocation.");

        var duplicate = requested
            .GroupBy(allocation => allocation.Bill.Id)
            .FirstOrDefault(group => group.Count() > 1);

        Guard.AgainstBrokenRule(
            duplicate is not null,
            "The same bill cannot be allocated twice on one payment.");

        _allocations.Clear();

        foreach (var allocation in requested)
        {
            Guard.AgainstNull(allocation.Bill);

            Guard.AgainstBrokenRule(
                allocation.Bill.VendorId != VendorId,
                "A payment can only settle bills belonging to the same vendor.");

            // Validates against the bill's outstanding amount without changing it: the bill is
            // only settled when the payment posts.
            AllocationRules.EnsureWithinOutstanding(
                0,
                allocation.Amount,
                allocation.Bill.OutstandingAmount,
                allocation.Bill.DocumentNumber);

            _allocations.Add(new PaymentAllocation(allocation.Bill.Id, allocation.Amount));
        }

        Amount = MoneyPrecision.Round(_allocations.Sum(allocation => allocation.AllocatedAmount));
    }

    public void Submit(string userId, DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        EnsureStatusIs(PaymentStatus.Draft, "submitted");

        Guard.AgainstBrokenRule(_allocations.Count == 0, "A payment requires at least one bill allocation.");
        Guard.AgainstBrokenRule(Amount <= 0, ValidationMessages.For(ValidationMessages.GreaterThanZero, "Payment amount"));

        Status = PaymentStatus.Submitted;
        SubmittedBy = userId;
        SubmittedAtUtc = whenUtc;
        RejectionReason = null;
    }

    /// <summary>BR-003 applied to payments: the preparer can never release the money.</summary>
    public void Approve(string userId, DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        EnsureStatusIs(PaymentStatus.Submitted, "approved");
        EnsureNotSelfApproval(userId);

        Status = PaymentStatus.Approved;
        ApprovedBy = userId;
        ApprovedAtUtc = whenUtc;
    }

    public void Reject(string userId, string reason)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        EnsureStatusIs(PaymentStatus.Submitted, "rejected");
        EnsureNotSelfApproval(userId);
        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.RejectionReasonRequired);

        Status = PaymentStatus.Draft;
        RejectionReason = reason.Trim();
        SubmittedBy = null;
        SubmittedAtUtc = null;
        ApprovedBy = null;
        ApprovedAtUtc = null;
    }

    /// <summary>
    /// Releases the payment: the ledger entry is written and each allocated bill is settled.
    /// </summary>
    public void Post(string userId, DateTimeOffset whenUtc, FiscalPeriod period, IReadOnlyCollection<VendorBill> bills)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        Guard.AgainstNull(period);
        Guard.AgainstNull(bills);

        EnsureStatusIs(PaymentStatus.Approved, "posted");

        Guard.AgainstBrokenRule(
            period.Id != FiscalPeriodId,
            "The supplied period does not match the payment's accounting period.");

        period.EnsureOpenForPosting();

        foreach (var allocation in _allocations)
        {
            var bill = bills.FirstOrDefault(candidate => candidate.Id == allocation.VendorBillId);
            Guard.AgainstMissingEntity(bill, nameof(VendorBill), allocation.VendorBillId);

            bill!.ApplyAllocation(allocation.AllocatedAmount);
        }

        Status = PaymentStatus.Posted;
        PostedBy = userId;
        PostedAtUtc = whenUtc;
    }

    public void MarkPosted(int journalId)
    {
        JournalId = journalId;
    }

    /// <summary>
    /// Voids a posted payment: the bills it settled are released so their outstanding balances
    /// return, and the caller posts the reversing journal.
    /// </summary>
    public void Void(string reason, IReadOnlyCollection<VendorBill> bills)
    {
        Guard.AgainstNull(bills);
        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.RejectionReasonRequired);

        Guard.AgainstConflict(
            Status != PaymentStatus.Posted,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, PaymentNumber, Status));

        foreach (var allocation in _allocations)
        {
            var bill = bills.FirstOrDefault(candidate => candidate.Id == allocation.VendorBillId);
            bill?.ReleaseAllocation(allocation.AllocatedAmount);
        }

        Status = PaymentStatus.Voided;
        VoidReason = reason.Trim();
    }

    public void EnsureDraft()
    {
        Guard.AgainstConflict(
            Status != PaymentStatus.Draft,
            ErrorMessages.For(ErrorMessages.DocumentNotDraft, PaymentNumber, Status));
    }

    private void EnsureStatusIs(PaymentStatus expected, string attemptedAction)
    {
        Guard.AgainstConflict(
            Status != expected,
            ErrorMessages.For(ErrorMessages.JournalWrongStatus, PaymentNumber, Status, attemptedAction));
    }

    private void EnsureNotSelfApproval(string userId)
    {
        var isCreator = string.Equals(CreatedBy, userId, StringComparison.Ordinal);
        var isSubmitter = string.Equals(SubmittedBy, userId, StringComparison.Ordinal);

        if (isCreator || isSubmitter)
        {
            throw new SelfApprovalNotAllowed(ErrorMessages.SelfApprovalNotAllowed);
        }
    }
}
