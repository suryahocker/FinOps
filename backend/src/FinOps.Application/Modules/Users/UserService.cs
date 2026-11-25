using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Users.Dtos;
using FinOps.Shared.Constants;
using FinOps.Shared.Contracts;
using FinOps.Shared.Enums;
using FinOps.Shared.Exceptions;
using FinOps.Shared.Messages;

namespace FinOps.Application.Modules.Users;

/// <summary>
/// User administration (FR-ADM-001). Includes the administrator password reset that replaces the
/// forgot-password flow by decision A-1.
/// </summary>
internal sealed class UserService : IUserService
{
    private readonly IIdentityService _identityService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public UserService(IIdentityService identityService, ICurrentUser currentUser, IAuditWriter auditWriter)
    {
        _identityService = identityService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<PagedResult<UserDto>> ListAsync(UserListQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var records = await _identityService.ListAsync(query, cancellationToken);
        var items = records.Items.Select(record => record.ToDto()).ToList();

        return new PagedResult<UserDto>(items, records.Page, records.PageSize, records.TotalCount);
    }

    public async Task<UserDto> GetAsync(string userId, CancellationToken cancellationToken)
    {
        var record = await FindRequiredAsync(userId, cancellationToken);
        return record.ToDto();
    }

    public async Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureRolesExist(request.Roles);

        var existing = await _identityService.FindByEmailAsync(request.Email, cancellationToken);
        Guard.AgainstConflict(existing is not null, ErrorMessages.EmailAlreadyRegistered);

        var created = await _identityService.CreateAsync(
            request.Email,
            request.FullName,
            request.Password,
            request.Roles,
            cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.Created,
            nameof(IdentityUserRecord),
            created.Id,
            $"Created user {created.Email} with roles {string.Join(", ", created.Roles)}",
            cancellationToken);

        return created.ToDto();
    }

    public async Task<UserDto> UpdateAsync(
        string userId,
        UpdateUserRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var record = await FindRequiredAsync(userId, cancellationToken);
        await _identityService.UpdateProfileAsync(record.Id, request.FullName, cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.Updated,
            nameof(IdentityUserRecord),
            record.Id,
            $"Full name set to {request.FullName}",
            cancellationToken);

        return await GetAsync(record.Id, cancellationToken);
    }

    public async Task<UserDto> SetRolesAsync(
        string userId,
        SetUserRolesRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        EnsureRolesExist(request.Roles);

        var record = await FindRequiredAsync(userId, cancellationToken);
        await EnsureAdminAccessRemainsAsync(record, request.Roles, cancellationToken);

        await _identityService.SetRolesAsync(record.Id, request.Roles, cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.RolesChanged,
            nameof(IdentityUserRecord),
            record.Id,
            $"Roles set to {string.Join(", ", request.Roles)}",
            cancellationToken);

        return await GetAsync(record.Id, cancellationToken);
    }

    public async Task<UserDto> SetActiveAsync(string userId, bool isActive, CancellationToken cancellationToken)
    {
        var record = await FindRequiredAsync(userId, cancellationToken);

        var isSelf = string.Equals(record.Id, _currentUser.UserId, StringComparison.Ordinal);
        Guard.AgainstBrokenRule(isSelf && !isActive, ErrorMessages.CannotDeactivateSelf);

        if (!isActive && record.Roles.Contains(ApplicationRoles.Admin, StringComparer.Ordinal))
        {
            await EnsureAnotherActiveAdminExistsAsync(cancellationToken);
        }

        await _identityService.SetActiveAsync(record.Id, isActive, cancellationToken);

        await _auditWriter.WriteAsync(
            isActive ? AuditAction.Activated : AuditAction.Deactivated,
            nameof(IdentityUserRecord),
            record.Id,
            $"{record.Email} was {(isActive ? "activated" : "deactivated")}",
            cancellationToken);

        return await GetAsync(record.Id, cancellationToken);
    }

    public async Task ResetPasswordAsync(
        string userId,
        ResetUserPasswordRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var record = await FindRequiredAsync(userId, cancellationToken);
        await _identityService.ResetPasswordAsync(record.Id, request.NewPassword, cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.PasswordReset,
            nameof(IdentityUserRecord),
            record.Id,
            $"Password reset by administrator for {record.Email}",
            cancellationToken);
    }

    public IReadOnlyList<string> GetAssignableRoles()
    {
        return ApplicationRoles.AllRoles;
    }

    private async Task<IdentityUserRecord> FindRequiredAsync(string userId, CancellationToken cancellationToken)
    {
        var normalizedId = Guard.AgainstNullOrWhiteSpace(userId);
        var record = await _identityService.FindByIdAsync(normalizedId, cancellationToken);

        return Guard.AgainstMissingEntity(record, "User", normalizedId);
    }

    private static void EnsureRolesExist(IReadOnlyList<string> roles)
    {
        Guard.AgainstBrokenRule(roles is null or { Count: 0 }, ValidationMessages.AtLeastOneRole);

        var allUnknown = roles!.Except(ApplicationRoles.AllRoles, StringComparer.Ordinal).ToList();
        Guard.AgainstBrokenRule(allUnknown.Count > 0, ValidationMessages.UnknownRole);
    }

    private async Task EnsureAdminAccessRemainsAsync(
        IdentityUserRecord record,
        IReadOnlyList<string> newRoles,
        CancellationToken cancellationToken)
    {
        var wasAdmin = record.Roles.Contains(ApplicationRoles.Admin, StringComparer.Ordinal);
        var staysAdmin = newRoles.Contains(ApplicationRoles.Admin, StringComparer.Ordinal);

        if (!wasAdmin || staysAdmin)
        {
            return;
        }

        var isSelf = string.Equals(record.Id, _currentUser.UserId, StringComparison.Ordinal);
        Guard.AgainstBrokenRule(isSelf, ErrorMessages.CannotRemoveOwnAdminRole);

        await EnsureAnotherActiveAdminExistsAsync(cancellationToken);
    }

    private async Task EnsureAnotherActiveAdminExistsAsync(CancellationToken cancellationToken)
    {
        var activeAdmins = await _identityService.CountActiveAdminsAsync(cancellationToken);
        Guard.AgainstBrokenRule(activeAdmins <= 1, ErrorMessages.LastAdminCannotBeRemoved);
    }
}
