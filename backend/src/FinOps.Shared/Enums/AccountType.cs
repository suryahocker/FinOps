namespace FinOps.Shared.Enums;

/// <summary>Classification that drives Trial Balance grouping and Profit &amp; Loss selection.</summary>
public enum AccountType : byte
{
    Asset = 1,
    Liability = 2,
    Equity = 3,
    Revenue = 4,
    Expense = 5
}
