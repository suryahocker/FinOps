using FinOps.Domain.Accounting;
using FinOps.Domain.Common;
using FinOps.Shared;

namespace FinOps.Domain.Banking;

public sealed class BankAccount : AuditableEntity, IAggregateRoot
{
    private BankAccount()
    {
    }

    public BankAccount(int companyId, string accountName, string accountNumber, string bankName, int ledgerAccountId)
    {
        CompanyId = companyId;
        AccountName = Guard.AgainstNullOrWhiteSpace(accountName);
        AccountNumber = Guard.AgainstNullOrWhiteSpace(accountNumber);
        BankName = Guard.AgainstNullOrWhiteSpace(bankName);
        LedgerAccountId = ledgerAccountId;
        IsActive = true;
    }

    public int CompanyId { get; private set; }

    public string AccountName { get; private set; } = string.Empty;

    public string AccountNumber { get; private set; } = string.Empty;

    public string BankName { get; private set; } = string.Empty;

    /// <summary>The cash-at-bank GL account this bank account posts through.</summary>
    public int LedgerAccountId { get; private set; }

    public ChartOfAccount? LedgerAccount { get; private set; }

    public bool IsActive { get; private set; }

    public void Update(string accountName, string accountNumber, string bankName)
    {
        AccountName = Guard.AgainstNullOrWhiteSpace(accountName);
        AccountNumber = Guard.AgainstNullOrWhiteSpace(accountNumber);
        BankName = Guard.AgainstNullOrWhiteSpace(bankName);
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }
}
