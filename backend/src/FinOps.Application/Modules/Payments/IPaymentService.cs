using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Payments.Dtos;

namespace FinOps.Application.Modules.Payments;

public interface IPaymentService
{
    Task<PagedResult<PaymentListItemDto>> ListAsync(PaymentListQuery query, CancellationToken cancellationToken);

    Task<PaymentDetailDto> GetAsync(int paymentId, CancellationToken cancellationToken);

    Task<PaymentDetailDto> CreateDraftAsync(SavePaymentRequest request, CancellationToken cancellationToken);

    Task<PaymentDetailDto> UpdateDraftAsync(
        int paymentId,
        SavePaymentRequest request,
        CancellationToken cancellationToken);

    Task DeleteDraftAsync(int paymentId, string? rowVersion, CancellationToken cancellationToken);

    Task<PaymentDetailDto> SubmitAsync(int paymentId, string? rowVersion, CancellationToken cancellationToken);

    /// <summary>BR-003 applied to payments: refused when the caller prepared or submitted it.</summary>
    Task<PaymentDetailDto> ApproveAsync(int paymentId, string? rowVersion, CancellationToken cancellationToken);

    Task<PaymentDetailDto> RejectAsync(
        int paymentId,
        RejectRequest request,
        CancellationToken cancellationToken);

    /// <summary>Releases the money: posts the ledger entry and settles the allocated bills.</summary>
    Task<PaymentDetailDto> PostAsync(int paymentId, string? rowVersion, CancellationToken cancellationToken);

    Task<PaymentDetailDto> VoidAsync(int paymentId, VoidRequest request, CancellationToken cancellationToken);

    /// <summary>The caller's payment approval queue, with their own submissions excluded.</summary>
    Task<IReadOnlyList<PendingPaymentDto>> ListPendingApprovalsAsync(CancellationToken cancellationToken);
}
