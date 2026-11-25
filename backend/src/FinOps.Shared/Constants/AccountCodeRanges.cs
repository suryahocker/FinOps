using FinOps.Shared.Enums;

namespace FinOps.Shared.Constants;

/// <summary>
/// Four-digit account coding convention (decision Q-03) used to validate that a code
/// matches the account type it is created under.
/// </summary>
public static class AccountCodeRanges
{
    private static readonly Dictionary<AccountType, (int From, int To)> Ranges = new()
    {
        [AccountType.Asset] = (1000, 1999),
        [AccountType.Liability] = (2000, 2999),
        [AccountType.Equity] = (3000, 3999),
        [AccountType.Revenue] = (4000, 4999),
        [AccountType.Expense] = (5000, 6999)
    };

    public static (int From, int To) For(AccountType accountType)
    {
        return Ranges.TryGetValue(accountType, out var range) ? range : (0, 9999);
    }

    public static bool Matches(AccountType accountType, string? accountCode)
    {
        if (string.IsNullOrWhiteSpace(accountCode) || !int.TryParse(accountCode, out var numericCode))
        {
            return false;
        }

        var (from, to) = For(accountType);
        return numericCode >= from && numericCode <= to;
    }

    public static NormalBalance NormalBalanceFor(AccountType accountType)
    {
        return accountType is AccountType.Asset or AccountType.Expense ? NormalBalance.Debit : NormalBalance.Credit;
    }
}
