using FinOps.Application.Modules.Journals.Dtos;

namespace FinOps.Application.Modules.Journals;

public interface IJournalService
{
    Task<PagedResult<JournalListItemDto>> ListAsync(JournalListQuery query, CancellationToken cancellationToken);

    Task<JournalDetailDto> GetAsync(int journalId, CancellationToken cancellationToken);

    Task<JournalDetailDto> CreateDraftAsync(SaveJournalRequest request, CancellationToken cancellationToken);

    Task<JournalDetailDto> UpdateDraftAsync(
        int journalId,
        SaveJournalRequest request,
        CancellationToken cancellationToken);

    Task DeleteDraftAsync(int journalId, string? rowVersion, CancellationToken cancellationToken);

    Task<JournalDetailDto> SubmitAsync(int journalId, string? rowVersion, CancellationToken cancellationToken);

    Task<JournalDetailDto> ApproveAsync(int journalId, string? rowVersion, CancellationToken cancellationToken);

    Task<JournalDetailDto> RejectAsync(
        int journalId,
        RejectJournalRequest request,
        CancellationToken cancellationToken);

    Task<JournalDetailDto> PostAsync(int journalId, string? rowVersion, CancellationToken cancellationToken);

    Task<JournalDetailDto> ReverseAsync(
        int journalId,
        ReverseJournalRequest request,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<PendingApprovalDto>> ListPendingApprovalsAsync(CancellationToken cancellationToken);

    Task<int> CountPendingApprovalsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<JournalAuditEntryDto>> GetAuditTrailAsync(
        int journalId,
        CancellationToken cancellationToken);
}
