using FinOps.Domain.Accounting;
using FinOps.Domain.Common;

namespace FinOps.Domain.Payables;

/// <summary>One expense line of a vendor bill.</summary>
public sealed class VendorBillLine : DocumentLine
{
    private VendorBillLine()
    {
    }

    internal VendorBillLine(int lineNumber, int accountId, string description, decimal quantity, decimal unitPrice)
        : base(lineNumber, accountId, description, quantity, unitPrice)
    {
    }

    public int VendorBillId { get; private set; }

    public VendorBill? VendorBill { get; private set; }

    public ChartOfAccount? Account { get; private set; }
}
