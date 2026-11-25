namespace FinOps.Shared.Enums;

/// <summary>Lifecycle shared by customer invoices and vendor bills.</summary>
public enum DocumentStatus : byte
{
    Draft = 0,
    Issued = 1,
    PartiallyPaid = 2,
    Paid = 3,
    Voided = 4
}
