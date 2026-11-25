namespace FinOps.Application.Modules.Auth.Dtos;

public sealed class LoginRequest
{
    public string Email { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;
}

public sealed record LoginResponse(
    string Token,
    DateTimeOffset ExpiresAtUtc,
    CurrentUserDto User);

public sealed record CurrentUserDto(
    string Id,
    string Email,
    string FullName,
    IReadOnlyList<string> Roles);

public sealed class ChangePasswordRequest
{
    public string CurrentPassword { get; set; } = string.Empty;

    public string NewPassword { get; set; } = string.Empty;
}
