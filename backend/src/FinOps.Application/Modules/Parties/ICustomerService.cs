using FinOps.Application.Modules.Parties.Dtos;

namespace FinOps.Application.Modules.Parties;

public interface ICustomerService
{
    Task<PagedResult<CustomerListItemDto>> ListAsync(PartyListQuery query, CancellationToken cancellationToken);

    Task<CustomerDto> GetAsync(int customerId, CancellationToken cancellationToken);

    Task<CustomerDto> CreateAsync(SaveCustomerRequest request, CancellationToken cancellationToken);

    Task<CustomerDto> UpdateAsync(int customerId, SaveCustomerRequest request, CancellationToken cancellationToken);

    Task<CustomerDto> SetActiveAsync(int customerId, bool isActive, CancellationToken cancellationToken);

    Task<IReadOnlyList<LookupItem>> LookupAsync(string? search, CancellationToken cancellationToken);

    /// <summary>Invoices still outstanding, which is what the receipt allocation grid lists.</summary>
    Task<IReadOnlyList<OpenDocumentDto>> GetOpenInvoicesAsync(int customerId, CancellationToken cancellationToken);

    Task<PartyBalanceDto> GetBalanceAsync(int customerId, CancellationToken cancellationToken);
}
