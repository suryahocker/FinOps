using FinOps.Domain.Accounting;
using FinOps.Domain.Common;

namespace FinOps.Domain.Receivables;

/// <summary>One revenue line of a customer invoice.</summary>
public sealed class CustomerInvoiceLine : DocumentLine
{
    private CustomerInvoiceLine()
    {
    }

    internal CustomerInvoiceLine(int lineNumber, int accountId, string description, decimal quantity, decimal unitPrice)
        : base(lineNumber, accountId, description, quantity, unitPrice)
    {
    }

    public int CustomerInvoiceId { get; private set; }

    public CustomerInvoice? CustomerInvoice { get; private set; }

    public ChartOfAccount? Account { get; private set; }
}
