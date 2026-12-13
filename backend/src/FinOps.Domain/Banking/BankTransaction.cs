using FinOps.Domain.Accounting;
using FinOps.Domain.Common;
using FinOps.Domain.Organization;

namespace FinOps.Domain.Banking;

/// <summary>
/// A cash movement recorded directly against a bank account (FR-BNK-001): a deposit, a
/// withdrawal, or a transfer between two bank accounts. It is posted the moment it is recorded,
/// and corrected by voiding, which reverses the ledger entry.
/// </summary>
public sealed class BankTransaction : AuditableEntity, IAggregateRoot
{
    private BankTransaction()
    {
    }

    private BankTransaction(
        int companyId,
        int bankAccountId,
        DateOnly transactionDate,
        int fiscalPeriodId,
        BankTransactionType transactionType,
        decimal amount,
        string description,
        string? reference,
        int? counterAccountId,
        int? counterBankAccountId)
    {
        Guard.AgainstBrokenRule(
            amount <= 0,
            ValidationMessages.For(ValidationMessages.GreaterThanZero, "Amount"));

        CompanyId = companyId;
        BankAccountId = bankAccountId;
        TransactionDate = transactionDate;
        FiscalPeriodId = fiscalPeriodId;
        TransactionType = transactionType;
        Amount = MoneyPrecision.Round(amount);
        Description = Guard.AgainstNullOrWhiteSpace(description);
        Reference = reference?.Trim();
        CounterAccountId = counterAccountId;
        CounterBankAccountId = counterBankAccountId;
        Status = PostingStatus.Posted;
    }

    public int CompanyId { get; private set; }

    public int BankAccountId { get; private set; }

    public BankAccount? BankAccount { get; private set; }

    public DateOnly TransactionDate { get; private set; }

    public int FiscalPeriodId { get; private set; }

    public FiscalPeriod? FiscalPeriod { get; private set; }

    public BankTransactionType TransactionType { get; private set; }

    public decimal Amount { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public string? Reference { get; private set; }

    /// <summary>The ledger account on the other side of a deposit or withdrawal.</summary>
    public int? CounterAccountId { get; private set; }

    public ChartOfAccount? CounterAccount { get; private set; }

    /// <summary>The destination bank account of a transfer.</summary>
    public int? CounterBankAccountId { get; private set; }

    public BankAccount? CounterBankAccount { get; private set; }

    public PostingStatus Status { get; private set; }

    public int? JournalId { get; private set; }

    public string? VoidReason { get; private set; }

    public bool IsTransfer
    {
        get { return TransactionType == BankTransactionType.Transfer; }
    }

    /// <summary>Signed effect on the bank account's ledger balance.</summary>
    public decimal SignedAmount
    {
        get { return TransactionType == BankTransactionType.Deposit ? Amount : -Amount; }
    }

    /// <summary>
    /// A deposit or withdrawal moves cash against a ledger account; a transfer moves it between
    /// two bank accounts. The required counterpart differs, so each is created explicitly.
    /// </summary>
    public static BankTransaction CreateMovement(
        int companyId,
        int bankAccountId,
        DateOnly transactionDate,
        int fiscalPeriodId,
        BankTransactionType transactionType,
        decimal amount,
        string description,
        string? reference,
        int counterAccountId)
    {
        Guard.AgainstBrokenRule(
            transactionType == BankTransactionType.Transfer,
            "A transfer must be created with CreateTransfer so the destination account is supplied.");

        return new BankTransaction(
            companyId,
            bankAccountId,
            transactionDate,
            fiscalPeriodId,
            transactionType,
            amount,
            description,
            reference,
            counterAccountId,
            counterBankAccountId: null);
    }

    public static BankTransaction CreateTransfer(
        int companyId,
        int fromBankAccountId,
        int toBankAccountId,
        DateOnly transactionDate,
        int fiscalPeriodId,
        decimal amount,
        string description,
        string? reference)
    {
        Guard.AgainstBrokenRule(
            fromBankAccountId == toBankAccountId,
            "A transfer must move cash between two different bank accounts.");

        return new BankTransaction(
            companyId,
            fromBankAccountId,
            transactionDate,
            fiscalPeriodId,
            BankTransactionType.Transfer,
            amount,
            description,
            reference,
            counterAccountId: null,
            counterBankAccountId: toBankAccountId);
    }

    public void MarkPosted(int journalId)
    {
        JournalId = journalId;
    }

    public void Void(string reason)
    {
        Guard.AgainstConflict(
            Status == PostingStatus.Voided,
            "This bank transaction has already been voided.");

        Guard.AgainstBrokenRule(string.IsNullOrWhiteSpace(reason), ErrorMessages.RejectionReasonRequired);

        Status = PostingStatus.Voided;
        VoidReason = reason.Trim();
    }
}
