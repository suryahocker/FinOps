using FinOps.Application.Modules.Documents.Dtos;

namespace FinOps.Application.Modules.Bills.Dtos;

public sealed record BillListItemDto(
    int Id,
    string DocumentNumber,
    int VendorId,
    string VendorName,
    DateOnly DocumentDate,
    DateOnly DueDate,
    string Description,
    decimal TotalAmount,
    decimal AllocatedAmount,
    decimal OutstandingAmount,
    DocumentStatus Status,
    bool IsOverdue);

public sealed record BillDetailDto(
    int Id,
    string DocumentNumber,
    int VendorId,
    string VendorCode,
    string VendorName,
    DateOnly DocumentDate,
    DateOnly DueDate,
    int FiscalPeriodId,
    string Description,
    string? Reference,
    decimal TotalAmount,
    decimal AllocatedAmount,
    decimal OutstandingAmount,
    DocumentStatus Status,
    int? JournalId,
    string? JournalNumber,
    string? VoidReason,
    string? CreatedByName,
    DateTimeOffset CreatedAtUtc,
    string RowVersion,
    IReadOnlyList<DocumentLineDto> Lines);

public sealed class BillListQuery : PagedQuery
{
    public int? VendorId { get; set; }

    public DocumentStatus? Status { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }

    public bool OverdueOnly { get; set; }

    public string? Search { get; set; }
}

public sealed class SaveBillRequest
{
    public int VendorId { get; set; }

    public DateOnly DocumentDate { get; set; }

    public DateOnly DueDate { get; set; }

    public string Description { get; set; } = string.Empty;

    public string? Reference { get; set; }

    public string? RowVersion { get; set; }

    public IList<SaveDocumentLineRequest> Lines { get; set; } = new List<SaveDocumentLineRequest>();
}
