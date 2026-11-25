using FinOps.Application.Modules.Users.Dtos;
using FinOps.Shared.Contracts;

namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// Everything the application needs from ASP.NET Core Identity, expressed without Identity types
/// so the application layer stays free of the implementation.
/// </summary>
public interface IIdentityService
{
    Task<IdentityUserRecord?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken);

    Task<IdentityUserRecord?> FindByIdAsync(string userId, CancellationToken cancellationToken);

    Task<IdentityUserRecord?> FindByEmailAsync(string email, CancellationToken cancellationToken);

    Task<PagedResult<IdentityUserRecord>> ListAsync(UserListQuery query, CancellationToken cancellationToken);

    Task<IdentityUserRecord> CreateAsync(
        string email,
        string fullName,
        string password,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken);

    Task UpdateProfileAsync(string userId, string fullName, CancellationToken cancellationToken);

    Task SetRolesAsync(string userId, IReadOnlyList<string> roles, CancellationToken cancellationToken);

    Task SetActiveAsync(string userId, bool isActive, CancellationToken cancellationToken);

    Task ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);

    /// <summary>Administrator password reset, which replaces the forgot-password flow (decision A-1).</summary>
    Task ResetPasswordAsync(string userId, string newPassword, CancellationToken cancellationToken);

    Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken);
}
