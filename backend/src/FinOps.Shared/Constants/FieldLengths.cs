namespace FinOps.Shared.Constants;

/// <summary>
/// Column lengths declared once and used by both the EF configuration and the validators,
/// so a validator can never disagree with the schema.
/// </summary>
public static class FieldLengths
{
    public const int AccountCode = 10;
    public const int DocumentNumber = 20;
    public const int Name = 200;
    public const int LegalName = 250;
    public const int Description = 500;
    public const int Reference = 50;
    public const int Reason = 500;
    public const int Email = 256;
    public const int Phone = 30;
    public const int TaxId = 50;
    public const int AddressLine = 200;
    public const int City = 100;
    public const int Region = 100;
    public const int PostalCode = 20;
    public const int Country = 100;
    public const int CurrencyCode = 3;
    public const int UserId = 450;
    public const int AuditAction = 50;
    public const int AuditEntityType = 100;
    public const int AuditEntityId = 50;
    public const int IpAddress = 45;
    public const int BankAccountNumber = 50;
}
