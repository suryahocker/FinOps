using FinOps.Application.Modules.Accounts.Dtos;

namespace FinOps.Application.Modules.Accounts;

public interface IChartOfAccountService
{
    Task<PagedResult<AccountListItemDto>> ListAsync(AccountListQuery query, CancellationToken cancellationToken);

    Task<AccountDto> GetAsync(int accountId, CancellationToken cancellationToken);

    Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken);

    Task<AccountDto> UpdateAsync(int accountId, UpdateAccountRequest request, CancellationToken cancellationToken);

    Task<AccountDto> SetActiveAsync(int accountId, bool isActive, CancellationToken cancellationToken);

    Task<IReadOnlyList<LookupItem>> LookupAsync(
        string? search,
        AccountType? accountType,
        CancellationToken cancellationToken);
}
