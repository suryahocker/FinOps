namespace FinOps.Shared.Enums;

/// <summary>Lifecycle shared by outgoing payments and incoming receipts.</summary>
public enum PaymentStatus : byte
{
    Draft = 0,
    Submitted = 1,
    Approved = 2,
    Posted = 3,
    Voided = 4
}
