using FinOps.Application.Modules.Banking.Dtos;

namespace FinOps.Application.Modules.Banking;

public interface IBankAccountService
{
    Task<PagedResult<BankAccountListItemDto>> ListAsync(
        BankAccountListQuery query,
        CancellationToken cancellationToken);

    Task<BankAccountDto> GetAsync(int bankAccountId, CancellationToken cancellationToken);

    Task<BankAccountDto> CreateAsync(SaveBankAccountRequest request, CancellationToken cancellationToken);

    Task<BankAccountDto> UpdateAsync(
        int bankAccountId,
        SaveBankAccountRequest request,
        CancellationToken cancellationToken);

    Task<BankAccountDto> SetActiveAsync(int bankAccountId, bool isActive, CancellationToken cancellationToken);

    Task<IReadOnlyList<LookupItem>> LookupAsync(string? search, CancellationToken cancellationToken);

    Task<BankBalanceDto> GetBalanceAsync(int bankAccountId, CancellationToken cancellationToken);
}
