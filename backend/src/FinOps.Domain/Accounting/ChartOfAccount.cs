using FinOps.Domain.Common;
using FinOps.Shared;
using FinOps.Shared.Constants;
using FinOps.Shared.Enums;
using FinOps.Shared.Messages;

namespace FinOps.Domain.Accounting;

/// <summary>
/// A general ledger account. Flat in the MVP by decision A-5; <see cref="ParentAccountId"/> is
/// present so hierarchy becomes a UI change later rather than a migration.
/// </summary>
public sealed class ChartOfAccount : AuditableEntity, IAggregateRoot
{
    private ChartOfAccount()
    {
    }

    public ChartOfAccount(int companyId, string accountCode, string name, AccountType accountType, string? description)
    {
        CompanyId = companyId;
        AccountCode = NormalizeCode(accountCode, accountType);
        Name = Guard.AgainstNullOrWhiteSpace(name);
        AccountType = accountType;
        NormalBalance = AccountCodeRanges.NormalBalanceFor(accountType);
        Description = description?.Trim();
        IsActive = true;
    }

    public int CompanyId { get; private set; }

    public string AccountCode { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public AccountType AccountType { get; private set; }

    public NormalBalance NormalBalance { get; private set; }

    public string? Description { get; private set; }

    public int? ParentAccountId { get; private set; }

    public ChartOfAccount? ParentAccount { get; private set; }

    public bool IsActive { get; private set; }

    public string DisplayName
    {
        get { return $"{AccountCode} - {Name}"; }
    }

    /// <summary>True for accounts that appear on the Profit &amp; Loss statement.</summary>
    public bool IsProfitAndLossAccount
    {
        get { return AccountType is AccountType.Revenue or AccountType.Expense; }
    }

    public void Update(string accountCode, string name, AccountType accountType, string? description)
    {
        AccountCode = NormalizeCode(accountCode, accountType);
        Name = Guard.AgainstNullOrWhiteSpace(name);
        AccountType = accountType;
        NormalBalance = AccountCodeRanges.NormalBalanceFor(accountType);
        Description = description?.Trim();
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    /// <summary>Guard used by every transaction line that references an account.</summary>
    public void EnsureUsableOnTransaction()
    {
        Guard.AgainstBrokenRule(
            !IsActive,
            ErrorMessages.For(ErrorMessages.AccountInactive, DisplayName));
    }

    private static string NormalizeCode(string accountCode, AccountType accountType)
    {
        var normalized = Guard.AgainstNullOrWhiteSpace(accountCode);
        var (from, to) = AccountCodeRanges.For(accountType);

        Guard.AgainstBrokenRule(
            !AccountCodeRanges.Matches(accountType, normalized),
            ValidationMessages.For(ValidationMessages.AccountCodeOutOfRange, accountType, from, to));

        return normalized;
    }
}
