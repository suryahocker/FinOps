namespace FinOps.Shared.Enums;

/// <summary>
/// Distinguishes journals a user typed from journals the system generated for a sub-ledger
/// document. Only <see cref="Manual"/> journals require maker-checker approval.
/// </summary>
public enum JournalSource : byte
{
    Manual = 0,
    Reversal = 1,
    CustomerInvoice = 2,
    VendorBill = 3,
    Payment = 4,
    BankTransaction = 5,
    Receipt = 6
}
