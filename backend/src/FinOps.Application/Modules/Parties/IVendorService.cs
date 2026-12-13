using FinOps.Application.Modules.Parties.Dtos;

namespace FinOps.Application.Modules.Parties;

public interface IVendorService
{
    Task<PagedResult<VendorListItemDto>> ListAsync(PartyListQuery query, CancellationToken cancellationToken);

    Task<VendorDto> GetAsync(int vendorId, CancellationToken cancellationToken);

    Task<VendorDto> CreateAsync(SaveVendorRequest request, CancellationToken cancellationToken);

    Task<VendorDto> UpdateAsync(int vendorId, SaveVendorRequest request, CancellationToken cancellationToken);

    Task<VendorDto> SetActiveAsync(int vendorId, bool isActive, CancellationToken cancellationToken);

    Task<IReadOnlyList<LookupItem>> LookupAsync(string? search, CancellationToken cancellationToken);

    /// <summary>Bills still outstanding, which is what the payment allocation grid lists.</summary>
    Task<IReadOnlyList<OpenDocumentDto>> GetOpenBillsAsync(int vendorId, CancellationToken cancellationToken);

    Task<PartyBalanceDto> GetBalanceAsync(int vendorId, CancellationToken cancellationToken);
}
