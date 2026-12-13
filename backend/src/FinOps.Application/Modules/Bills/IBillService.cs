using FinOps.Application.Modules.Bills.Dtos;
using FinOps.Application.Modules.Documents.Dtos;

namespace FinOps.Application.Modules.Bills;

public interface IBillService
{
    Task<PagedResult<BillListItemDto>> ListAsync(BillListQuery query, CancellationToken cancellationToken);

    Task<BillDetailDto> GetAsync(int billId, CancellationToken cancellationToken);

    Task<BillDetailDto> CreateDraftAsync(SaveBillRequest request, CancellationToken cancellationToken);

    Task<BillDetailDto> UpdateDraftAsync(int billId, SaveBillRequest request, CancellationToken cancellationToken);

    Task DeleteDraftAsync(int billId, string? rowVersion, CancellationToken cancellationToken);

    /// <summary>Posts debit the expense account on each line and credit Accounts Payable.</summary>
    Task<BillDetailDto> ReceiveAsync(int billId, string? rowVersion, CancellationToken cancellationToken);

    Task<BillDetailDto> VoidAsync(int billId, VoidRequest request, CancellationToken cancellationToken);
}
