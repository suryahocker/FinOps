using FinOps.Domain.Common;

namespace FinOps.Domain.Receivables;

/// <summary>Links a receipt to one invoice it settles.</summary>
public sealed class ReceiptAllocation : BaseEntity
{
    private ReceiptAllocation()
    {
    }

    internal ReceiptAllocation(int customerInvoiceId, decimal allocatedAmount)
    {
        CustomerInvoiceId = customerInvoiceId;
        AllocatedAmount = MoneyPrecision.Round(allocatedAmount);
    }

    public int ReceiptId { get; private set; }

    public int CustomerInvoiceId { get; private set; }

    public CustomerInvoice? CustomerInvoice { get; private set; }

    public decimal AllocatedAmount { get; private set; }
}
