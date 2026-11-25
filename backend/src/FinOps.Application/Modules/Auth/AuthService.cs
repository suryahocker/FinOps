using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Auth.Dtos;
using FinOps.Application.Modules.Users.Dtos;
using FinOps.Shared;
using FinOps.Shared.Enums;
using FinOps.Shared.Exceptions;
using FinOps.Shared.Messages;

namespace FinOps.Application.Modules.Auth;

/// <summary>
/// Sign-in and password self-service (FR-AUTH-001). Failed attempts and successful sign-ins are
/// both audited, which the audit interceptor cannot see because no entity changes.
/// </summary>
internal sealed class AuthService : IAuthService
{
    private readonly IIdentityService _identityService;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly ICurrentUser _currentUser;
    private readonly IAuditWriter _auditWriter;

    public AuthService(
        IIdentityService identityService,
        IJwtTokenService jwtTokenService,
        ICurrentUser currentUser,
        IAuditWriter auditWriter)
    {
        _identityService = identityService;
        _jwtTokenService = jwtTokenService;
        _currentUser = currentUser;
        _auditWriter = auditWriter;
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var user = await _identityService.ValidateCredentialsAsync(
            request.Email,
            request.Password,
            cancellationToken);

        if (user is null)
        {
            await _auditWriter.WriteAsync(
                AuditAction.LoginFailed,
                nameof(IdentityUserRecord),
                request.Email,
                "Sign-in failed: invalid credentials or unknown account.",
                cancellationToken);

            throw new UnauthorizedException(ErrorMessages.InvalidCredentials);
        }

        if (!user.IsActive)
        {
            await _auditWriter.WriteAsync(
                AuditAction.LoginFailed,
                nameof(IdentityUserRecord),
                user.Id,
                "Sign-in refused: the account is deactivated.",
                cancellationToken);

            throw new UnauthorizedException(ErrorMessages.AccountDeactivated);
        }

        var (token, expiresAtUtc) = _jwtTokenService.CreateAccessToken(
            user.Id,
            user.Email,
            user.FullName,
            user.Roles);

        await _auditWriter.WriteAsync(
            AuditAction.LoggedIn,
            nameof(IdentityUserRecord),
            user.Id,
            $"{user.Email} signed in.",
            cancellationToken);

        return new LoginResponse(token, expiresAtUtc, ToCurrentUser(user));
    }

    public async Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken)
    {
        var userId = _currentUser.RequireUserId();
        var user = await _identityService.FindByIdAsync(userId, cancellationToken);
        var resolved = Guard.AgainstMissingEntity(user, "User", userId);

        if (!resolved.IsActive)
        {
            throw new UnauthorizedException(ErrorMessages.AccountDeactivated);
        }

        return ToCurrentUser(resolved);
    }

    public async Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var userId = _currentUser.RequireUserId();
        await _identityService.ChangePasswordAsync(
            userId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.PasswordChanged,
            nameof(IdentityUserRecord),
            userId,
            "The user changed their own password.",
            cancellationToken);
    }

    public Task LogoutAsync(CancellationToken cancellationToken)
    {
        return _auditWriter.WriteAsync(
            AuditAction.LoggedOut,
            nameof(IdentityUserRecord),
            _currentUser.UserId ?? "unknown",
            $"{_currentUser.UserName} signed out.",
            cancellationToken);
    }

    private static CurrentUserDto ToCurrentUser(IdentityUserRecord user)
    {
        return new CurrentUserDto(user.Id, user.Email, user.FullName, user.Roles);
    }
}
