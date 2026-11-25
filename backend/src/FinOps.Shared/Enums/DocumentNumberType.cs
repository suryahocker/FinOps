namespace FinOps.Shared.Enums;

/// <summary>Key of a document numbering sequence. Formats live in DocumentNumberFormats.</summary>
public enum DocumentNumberType : byte
{
    Journal = 1,
    CustomerInvoice = 2,
    Receipt = 3,
    VendorBill = 4,
    Payment = 5
}
