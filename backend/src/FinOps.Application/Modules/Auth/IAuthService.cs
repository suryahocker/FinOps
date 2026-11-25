using FinOps.Application.Modules.Auth.Dtos;

namespace FinOps.Application.Modules.Auth;

public interface IAuthService
{
    Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<CurrentUserDto> GetCurrentUserAsync(CancellationToken cancellationToken);

    Task ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken);

    Task LogoutAsync(CancellationToken cancellationToken);
}
