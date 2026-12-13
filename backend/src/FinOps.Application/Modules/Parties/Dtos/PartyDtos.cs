namespace FinOps.Application.Modules.Parties.Dtos;

/// <summary>Contact and address block shared by the customer and vendor payloads.</summary>
public sealed class PartyContactRequest
{
    public string? ContactName { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public string? AddressLine1 { get; set; }

    public string? AddressLine2 { get; set; }

    public string? City { get; set; }

    public string? Region { get; set; }

    public string? PostalCode { get; set; }

    public string? Country { get; set; }
}

public sealed record PartyContactDto(
    string? ContactName,
    string? Email,
    string? Phone,
    string? AddressLine1,
    string? AddressLine2,
    string? City,
    string? Region,
    string? PostalCode,
    string? Country);

public sealed record CustomerDto(
    int Id,
    string CustomerCode,
    string Name,
    int PaymentTermDays,
    bool IsActive,
    PartyContactDto Contact);

public sealed record CustomerListItemDto(
    int Id,
    string CustomerCode,
    string Name,
    int PaymentTermDays,
    string? Email,
    bool IsActive,
    decimal OutstandingAmount);

public sealed record VendorDto(
    int Id,
    string VendorCode,
    string Name,
    int PaymentTermDays,
    bool IsActive,
    PartyContactDto Contact);

public sealed record VendorListItemDto(
    int Id,
    string VendorCode,
    string Name,
    int PaymentTermDays,
    string? Email,
    bool IsActive,
    decimal OutstandingAmount);

public sealed record PartyBalanceDto(
    int PartyId,
    string Code,
    string Name,
    decimal TotalOutstanding,
    decimal OverdueAmount,
    int OpenDocumentCount);

/// <summary>A document still awaiting settlement, used by the allocation grids.</summary>
public sealed record OpenDocumentDto(
    int Id,
    string DocumentNumber,
    DateOnly DocumentDate,
    DateOnly DueDate,
    decimal TotalAmount,
    decimal AllocatedAmount,
    decimal OutstandingAmount,
    bool IsOverdue);

public sealed class PartyListQuery : PagedQuery
{
    public string? Search { get; set; }

    public bool? IsActive { get; set; }
}

public sealed class SaveCustomerRequest
{
    public string CustomerCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int PaymentTermDays { get; set; } = 30;

    public PartyContactRequest Contact { get; set; } = new();
}

public sealed class SaveVendorRequest
{
    public string VendorCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int PaymentTermDays { get; set; } = 30;

    public PartyContactRequest Contact { get; set; } = new();
}
