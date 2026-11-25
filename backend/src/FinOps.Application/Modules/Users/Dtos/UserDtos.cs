using FinOps.Shared.Contracts;

namespace FinOps.Application.Modules.Users.Dtos;

public sealed record UserDto(
    string Id,
    string Email,
    string FullName,
    bool IsActive,
    DateTimeOffset? LastLoginAtUtc,
    IReadOnlyList<string> Roles);

public sealed class UserListQuery : PagedQuery
{
    public string? Search { get; set; }

    public bool? IsActive { get; set; }

    public string? Role { get; set; }
}

public sealed class CreateUserRequest
{
    public string Email { get; set; } = string.Empty;

    public string FullName { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

public sealed class UpdateUserRequest
{
    public string FullName { get; set; } = string.Empty;
}

public sealed class SetUserRolesRequest
{
    public IReadOnlyList<string> Roles { get; set; } = Array.Empty<string>();
}

public sealed class ResetUserPasswordRequest
{
    public string NewPassword { get; set; } = string.Empty;
}
