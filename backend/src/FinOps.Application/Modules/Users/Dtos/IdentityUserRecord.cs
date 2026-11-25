namespace FinOps.Application.Modules.Users.Dtos;

/// <summary>
/// Identity data expressed as a plain record, so the application layer never references
/// ASP.NET Core Identity types.
/// </summary>
public sealed record IdentityUserRecord(
    string Id,
    string Email,
    string FullName,
    bool IsActive,
    DateTimeOffset? LastLoginAtUtc,
    IReadOnlyList<string> Roles);
