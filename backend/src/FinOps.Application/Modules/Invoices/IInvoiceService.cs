using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Invoices.Dtos;

namespace FinOps.Application.Modules.Invoices;

public interface IInvoiceService
{
    Task<PagedResult<InvoiceListItemDto>> ListAsync(InvoiceListQuery query, CancellationToken cancellationToken);

    Task<InvoiceDetailDto> GetAsync(int invoiceId, CancellationToken cancellationToken);

    Task<InvoiceDetailDto> CreateDraftAsync(SaveInvoiceRequest request, CancellationToken cancellationToken);

    Task<InvoiceDetailDto> UpdateDraftAsync(
        int invoiceId,
        SaveInvoiceRequest request,
        CancellationToken cancellationToken);

    Task DeleteDraftAsync(int invoiceId, string? rowVersion, CancellationToken cancellationToken);

    /// <summary>Posts debit Accounts Receivable and credit the revenue account on each line.</summary>
    Task<InvoiceDetailDto> IssueAsync(int invoiceId, string? rowVersion, CancellationToken cancellationToken);

    Task<InvoiceDetailDto> VoidAsync(int invoiceId, VoidRequest request, CancellationToken cancellationToken);
}
