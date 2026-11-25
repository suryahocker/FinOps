using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Users.Dtos;
using FinOps.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Infrastructure.Identity;

/// <summary>
/// The only class that touches ASP.NET Core Identity. Roles for a page of users are loaded with
/// one join instead of a call per user.
/// </summary>
internal sealed class IdentityService : IIdentityService
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly FinOpsDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public IdentityService(
        UserManager<ApplicationUser> userManager,
        FinOpsDbContext dbContext,
        IDateTimeProvider dateTimeProvider)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<IdentityUserRecord?> ValidateCredentialsAsync(
        string email,
        string password,
        CancellationToken cancellationToken)
    {
        var user = await _userManager.FindByEmailAsync(email ?? string.Empty);
        if (user is null || !await _userManager.CheckPasswordAsync(user, password ?? string.Empty))
        {
            return null;
        }

        if (user.IsActive)
        {
            user.LastLoginAtUtc = _dateTimeProvider.UtcNow;
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return await ToRecordAsync(user);
    }

    public async Task<IdentityUserRecord?> FindByIdAsync(string userId, CancellationToken cancellationToken)
    {
        var user = await _userManager.Users
            .FirstOrDefaultAsync(candidate => candidate.Id == userId, cancellationToken);

        return user is null ? null : await ToRecordAsync(user);
    }

    public async Task<IdentityUserRecord?> FindByEmailAsync(string email, CancellationToken cancellationToken)
    {
        var normalizedEmail = (email ?? string.Empty).ToUpperInvariant();
        var user = await _userManager.Users
            .FirstOrDefaultAsync(candidate => candidate.NormalizedEmail == normalizedEmail, cancellationToken);

        return user is null ? null : await ToRecordAsync(user);
    }

    public async Task<PagedResult<IdentityUserRecord>> ListAsync(
        UserListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var users = _userManager.Users
            .AsNoTracking()
            .WhereIfHasText(
                query.Search,
                text => user => user.FullName.Contains(text) || (user.Email != null && user.Email.Contains(text)))
            .WhereIf(query.IsActive.HasValue, user => user.IsActive == query.IsActive!.Value);

        if (!string.IsNullOrWhiteSpace(query.Role))
        {
            var roleName = query.Role.Trim();
            var userIdsInRole = from userRole in _dbContext.UserRoles
                join role in _dbContext.Roles on userRole.RoleId equals role.Id
                where role.Name == roleName
                select userRole.UserId;

            users = users.Where(user => userIdsInRole.Contains(user.Id));
        }

        var page = await users
            .OrderBy(user => user.FullName)
            .Select(user => new
            {
                user.Id,
                user.Email,
                user.FullName,
                user.IsActive,
                user.LastLoginAtUtc
            })
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        var pageUserIds = page.Items.Select(user => user.Id).ToList();
        var rolesByUser = await LoadRolesAsync(pageUserIds, cancellationToken);

        var records = page.Items
            .Select(user => new IdentityUserRecord(
                user.Id,
                user.Email ?? string.Empty,
                user.FullName,
                user.IsActive,
                user.LastLoginAtUtc,
                rolesByUser.TryGetValue(user.Id, out var roles) ? roles : Array.Empty<string>()))
            .ToList();

        return new PagedResult<IdentityUserRecord>(records, page.Page, page.PageSize, page.TotalCount);
    }

    public async Task<IdentityUserRecord> CreateAsync(
        string email,
        string fullName,
        string password,
        IReadOnlyList<string> roles,
        CancellationToken cancellationToken)
    {
        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            IsActive = true,
            EmailConfirmed = true
        };

        var creation = await _userManager.CreateAsync(user, password);
        EnsureSucceeded(creation);

        var roleAssignment = await _userManager.AddToRolesAsync(user, roles ?? Array.Empty<string>());
        EnsureSucceeded(roleAssignment);

        return await ToRecordAsync(user);
    }

    public async Task UpdateProfileAsync(string userId, string fullName, CancellationToken cancellationToken)
    {
        var user = await LoadRequiredAsync(userId);

        user.FullName = Guard.AgainstNullOrWhiteSpace(fullName);
        EnsureSucceeded(await _userManager.UpdateAsync(user));
    }

    public async Task SetRolesAsync(string userId, IReadOnlyList<string> roles, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(roles);

        var user = await LoadRequiredAsync(userId);
        var currentRoles = await _userManager.GetRolesAsync(user);

        var removals = currentRoles.Except(roles, StringComparer.Ordinal).ToList();
        var additions = roles.Except(currentRoles, StringComparer.Ordinal).ToList();

        if (removals.Count > 0)
        {
            EnsureSucceeded(await _userManager.RemoveFromRolesAsync(user, removals));
        }

        if (additions.Count > 0)
        {
            EnsureSucceeded(await _userManager.AddToRolesAsync(user, additions));
        }
    }

    public async Task SetActiveAsync(string userId, bool isActive, CancellationToken cancellationToken)
    {
        var user = await LoadRequiredAsync(userId);

        user.IsActive = isActive;
        EnsureSucceeded(await _userManager.UpdateAsync(user));
    }

    public async Task ChangePasswordAsync(
        string userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken)
    {
        var user = await LoadRequiredAsync(userId);

        if (!await _userManager.CheckPasswordAsync(user, currentPassword ?? string.Empty))
        {
            throw new BusinessRuleException(ErrorMessages.CurrentPasswordIncorrect);
        }

        EnsureSucceeded(await _userManager.ChangePasswordAsync(user, currentPassword!, newPassword));
    }

    public async Task ResetPasswordAsync(string userId, string newPassword, CancellationToken cancellationToken)
    {
        var user = await LoadRequiredAsync(userId);
        var resetToken = await _userManager.GeneratePasswordResetTokenAsync(user);

        EnsureSucceeded(await _userManager.ResetPasswordAsync(user, resetToken, newPassword));
    }

    public async Task<int> CountActiveAdminsAsync(CancellationToken cancellationToken)
    {
        var adminUserIds = from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles on userRole.RoleId equals role.Id
            where role.Name == ApplicationRoles.Admin
            select userRole.UserId;

        return await _userManager.Users
            .AsNoTracking()
            .CountAsync(user => user.IsActive && adminUserIds.Contains(user.Id), cancellationToken);
    }

    private async Task<Dictionary<string, string[]>> LoadRolesAsync(
        List<string> userIds,
        CancellationToken cancellationToken)
    {
        if (userIds.Count == 0)
        {
            return new Dictionary<string, string[]>(StringComparer.Ordinal);
        }

        var pairs = await (from userRole in _dbContext.UserRoles
            join role in _dbContext.Roles on userRole.RoleId equals role.Id
            where userIds.Contains(userRole.UserId)
            select new { userRole.UserId, RoleName = role.Name ?? string.Empty })
            .ToListAsync(cancellationToken);

        return pairs
            .GroupBy(pair => pair.UserId, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(pair => pair.RoleName).ToArray(),
                StringComparer.Ordinal);
    }

    private async Task<ApplicationUser> LoadRequiredAsync(string userId)
    {
        var user = await _userManager.FindByIdAsync(Guard.AgainstNullOrWhiteSpace(userId));
        return Guard.AgainstMissingEntity(user, "User", userId);
    }

    private async Task<IdentityUserRecord> ToRecordAsync(ApplicationUser user)
    {
        var roles = await _userManager.GetRolesAsync(user);

        return new IdentityUserRecord(
            user.Id,
            user.Email ?? string.Empty,
            user.FullName,
            user.IsActive,
            user.LastLoginAtUtc,
            roles.ToArray());
    }

    /// <summary>Turns Identity's result object into the application's validation contract.</summary>
    private static void EnsureSucceeded(IdentityResult result)
    {
        if (result.Succeeded)
        {
            return;
        }

        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal)
        {
            ["identity"] = result.Errors.Select(error => error.Description).ToArray()
        };

        throw new ValidationFailedException(errors);
    }
}
