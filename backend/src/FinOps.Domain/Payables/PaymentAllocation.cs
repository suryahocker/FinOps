using FinOps.Domain.Common;

namespace FinOps.Domain.Payables;

/// <summary>Links a payment to one bill it settles.</summary>
public sealed class PaymentAllocation : BaseEntity
{
    private PaymentAllocation()
    {
    }

    internal PaymentAllocation(int vendorBillId, decimal allocatedAmount)
    {
        VendorBillId = vendorBillId;
        AllocatedAmount = MoneyPrecision.Round(allocatedAmount);
    }

    public int PaymentId { get; private set; }

    public int VendorBillId { get; private set; }

    public VendorBill? VendorBill { get; private set; }

    public decimal AllocatedAmount { get; private set; }
}
