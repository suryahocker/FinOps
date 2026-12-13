namespace FinOps.Domain.Common;

/// <summary>
/// Shared shape of an invoice or bill line. Quantity times unit price is rounded once, here, so
/// the line amount and the document total can never disagree.
/// </summary>
public abstract class DocumentLine : BaseEntity
{
    protected DocumentLine()
    {
    }

    protected DocumentLine(int lineNumber, int accountId, string description, decimal quantity, decimal unitPrice)
    {
        Guard.AgainstBrokenRule(
            quantity <= 0,
            ValidationMessages.For(ValidationMessages.GreaterThanZero, "Quantity"));

        Guard.AgainstNegative(unitPrice);

        LineNumber = lineNumber;
        AccountId = accountId;
        Description = Guard.AgainstNullOrWhiteSpace(description);
        Quantity = quantity;
        UnitPrice = MoneyPrecision.Round(unitPrice);
        Amount = MoneyPrecision.Round(quantity * unitPrice);
    }

    public int LineNumber { get; private set; }

    public int AccountId { get; private set; }

    public string Description { get; private set; } = string.Empty;

    public decimal Quantity { get; private set; }

    public decimal UnitPrice { get; private set; }

    public decimal Amount { get; private set; }
}
