using FinOps.Domain.Common;
using FinOps.Shared;

namespace FinOps.Domain.Organization;

/// <summary>
/// The single company profile. MVP is deliberately single-company, so this behaves as a
/// singleton row rather than a collection.
/// </summary>
public sealed class Company : AuditableEntity, IAggregateRoot
{
    private Company()
    {
    }

    public Company(string name, string legalName, string baseCurrencyCode, int fiscalYearStartMonth)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name);
        LegalName = Guard.AgainstNullOrWhiteSpace(legalName);
        BaseCurrencyCode = Guard.AgainstNullOrWhiteSpace(baseCurrencyCode).ToUpperInvariant();
        FiscalYearStartMonth = NormalizeStartMonth(fiscalYearStartMonth);
    }

    public string Name { get; private set; } = string.Empty;

    public string LegalName { get; private set; } = string.Empty;

    public string? TaxId { get; private set; }

    public string? AddressLine1 { get; private set; }

    public string? AddressLine2 { get; private set; }

    public string? City { get; private set; }

    public string? Region { get; private set; }

    public string? PostalCode { get; private set; }

    public string? Country { get; private set; }

    public string? Email { get; private set; }

    public string? Phone { get; private set; }

    public string BaseCurrencyCode { get; private set; } = "USD";

    public int FiscalYearStartMonth { get; private set; } = 1;

    public void UpdateProfile(
        string name,
        string legalName,
        string? taxId,
        string? email,
        string? phone,
        int fiscalYearStartMonth)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name);
        LegalName = Guard.AgainstNullOrWhiteSpace(legalName);
        TaxId = taxId?.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
        FiscalYearStartMonth = NormalizeStartMonth(fiscalYearStartMonth);
    }

    public void UpdateAddress(
        string? addressLine1,
        string? addressLine2,
        string? city,
        string? region,
        string? postalCode,
        string? country)
    {
        AddressLine1 = addressLine1?.Trim();
        AddressLine2 = addressLine2?.Trim();
        City = city?.Trim();
        Region = region?.Trim();
        PostalCode = postalCode?.Trim();
        Country = country?.Trim();
    }

    private static int NormalizeStartMonth(int month)
    {
        return month is >= 1 and <= 12 ? month : 1;
    }
}
