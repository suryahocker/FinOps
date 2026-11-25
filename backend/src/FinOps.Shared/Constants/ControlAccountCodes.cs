namespace FinOps.Shared.Constants;

/// <summary>
/// Control accounts the application reads by code: the dashboard derives the receivable and
/// payable positions from these ledger balances rather than from a sub-ledger total.
/// </summary>
public static class ControlAccountCodes
{
    public const string AccountsReceivable = "1200";
    public const string AccountsPayable = "2000";
    public const string OperatingBank = "1010";
}
