namespace FinOps.Application.Modules.Accounts.Dtos;

public sealed record AccountDto(
    int Id,
    string AccountCode,
    string Name,
    AccountType AccountType,
    NormalBalance NormalBalance,
    string? Description,
    int? ParentAccountId,
    bool IsActive);

public sealed record AccountListItemDto(
    int Id,
    string AccountCode,
    string Name,
    AccountType AccountType,
    NormalBalance NormalBalance,
    bool IsActive);

public sealed class AccountListQuery : PagedQuery
{
    public string? Search { get; set; }

    public AccountType? AccountType { get; set; }

    public bool? IsActive { get; set; }
}

public sealed class CreateAccountRequest
{
    public string AccountCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public AccountType AccountType { get; set; }

    public string? Description { get; set; }
}

public sealed class UpdateAccountRequest
{
    public string AccountCode { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public AccountType AccountType { get; set; }

    public string? Description { get; set; }
}
