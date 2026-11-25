using FinOps.Domain.Common;
using FinOps.Shared;
using FinOps.Shared.Constants;
using FinOps.Shared.Messages;

namespace FinOps.Domain.Accounting;

/// <summary>
/// One side of a double entry. Exactly one of debit or credit carries an amount, which the
/// database also enforces through CK_JournalLines_OneSided.
/// </summary>
public sealed class JournalLine : BaseEntity
{
    private JournalLine()
    {
    }

    internal JournalLine(int lineNumber, int accountId, decimal debit, decimal credit, string? description)
    {
        var roundedDebit = MoneyPrecision.Round(Guard.AgainstNegative(debit));
        var roundedCredit = MoneyPrecision.Round(Guard.AgainstNegative(credit));

        Guard.AgainstBrokenRule(
            IsBothSidesOrNeither(roundedDebit, roundedCredit),
            ValidationMessages.JournalLineOneSided);

        LineNumber = lineNumber;
        AccountId = accountId;
        Debit = roundedDebit;
        Credit = roundedCredit;
        Description = description?.Trim();
    }

    public int JournalId { get; private set; }

    public Journal? Journal { get; private set; }

    public int LineNumber { get; private set; }

    public int AccountId { get; private set; }

    public ChartOfAccount? Account { get; private set; }

    public decimal Debit { get; private set; }

    public decimal Credit { get; private set; }

    public string? Description { get; private set; }

    /// <summary>Signed amount used by ledger projections: positive for debits.</summary>
    public decimal SignedAmount
    {
        get { return Debit - Credit; }
    }

    internal void Renumber(int lineNumber)
    {
        LineNumber = lineNumber;
    }

    private static bool IsBothSidesOrNeither(decimal debit, decimal credit)
    {
        return (debit > 0 && credit > 0) || (debit == 0 && credit == 0);
    }
}
