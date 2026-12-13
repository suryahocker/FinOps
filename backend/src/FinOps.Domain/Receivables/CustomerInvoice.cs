using FinOps.Domain.Common;

namespace FinOps.Domain.Receivables;

/// <summary>
/// A customer invoice (FR-AR-002, FR-AR-004). Issuing it posts debit Accounts Receivable and
/// credit the revenue account on each line; receipts then settle it through allocations.
/// </summary>
public sealed class CustomerInvoice : AllocatableDocument, IAggregateRoot
{
    private readonly List<CustomerInvoiceLine> _lines = new();

    private CustomerInvoice()
    {
    }

    private CustomerInvoice(
        int companyId,
        int customerId,
        string invoiceNumber,
        DateOnly invoiceDate,
        DateOnly dueDate,
        int fiscalPeriodId,
        string description,
        string? reference)
        : base(companyId, invoiceNumber, invoiceDate, dueDate, fiscalPeriodId, description, reference)
    {
        CustomerId = customerId;
    }

    public int CustomerId { get; private set; }

    public Customer? Customer { get; private set; }

    public IReadOnlyList<CustomerInvoiceLine> Lines
    {
        get { return _lines.AsReadOnly(); }
    }

    public static CustomerInvoice CreateDraft(
        int companyId,
        int customerId,
        string invoiceNumber,
        DateOnly invoiceDate,
        DateOnly dueDate,
        int fiscalPeriodId,
        string description,
        string? reference)
    {
        return new CustomerInvoice(
            companyId,
            customerId,
            invoiceNumber,
            invoiceDate,
            dueDate,
            fiscalPeriodId,
            description,
            reference);
    }

    public void ChangeCustomer(int customerId)
    {
        EnsureDraft();
        CustomerId = customerId;
    }

    /// <summary>Replaces every line in one step, which is how the invoice form saves a draft.</summary>
    public void ReplaceLines(IEnumerable<(int AccountId, string Description, decimal Quantity, decimal UnitPrice)> lines)
    {
        EnsureDraft();
        Guard.AgainstNull(lines);

        _lines.Clear();

        var lineNumber = 1;
        foreach (var line in lines)
        {
            _lines.Add(new CustomerInvoiceLine(lineNumber, line.AccountId, line.Description, line.Quantity, line.UnitPrice));
            lineNumber++;
        }

        Guard.AgainstBrokenRule(_lines.Count == 0, "An invoice requires at least one line.");
        SetTotal(_lines.Sum(line => line.Amount));
    }
}
