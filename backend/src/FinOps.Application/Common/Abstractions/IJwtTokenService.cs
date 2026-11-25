namespace FinOps.Application.Common.Abstractions;

public interface IJwtTokenService
{
    (string Token, DateTimeOffset ExpiresAtUtc) CreateAccessToken(
        string userId,
        string email,
        string fullName,
        IReadOnlyList<string> roles);
}
