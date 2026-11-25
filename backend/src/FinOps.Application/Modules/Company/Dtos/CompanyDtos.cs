namespace FinOps.Application.Modules.Company.Dtos;

public sealed record CompanyDto(
    int Id,
    string Name,
    string LegalName,
    string? TaxId,
    string? Email,
    string? Phone,
    string BaseCurrencyCode,
    int FiscalYearStartMonth,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country);

public sealed class UpdateCompanyRequest
{
    public string Name { get; set; } = string.Empty;

    public string LegalName { get; set; } = string.Empty;

    public string? TaxId { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public int FiscalYearStartMonth { get; set; } = 1;

    public string? AddressLine1 { get; set; }

    public string? AddressLine2 { get; set; }

    public string? City { get; set; }

    public string? Region { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }
}
