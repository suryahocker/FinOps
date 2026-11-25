using FinOps.Application.Modules.Users.Dtos;
using FinOps.Shared.Contracts;

namespace FinOps.Application.Modules.Users;

public interface IUserService
{
    Task<PagedResult<UserDto>> ListAsync(UserListQuery query, CancellationToken cancellationToken);

    Task<UserDto> GetAsync(string userId, CancellationToken cancellationToken);

    Task<UserDto> CreateAsync(CreateUserRequest request, CancellationToken cancellationToken);

    Task<UserDto> UpdateAsync(string userId, UpdateUserRequest request, CancellationToken cancellationToken);

    Task<UserDto> SetRolesAsync(string userId, SetUserRolesRequest request, CancellationToken cancellationToken);

    Task<UserDto> SetActiveAsync(string userId, bool isActive, CancellationToken cancellationToken);

    Task ResetPasswordAsync(string userId, ResetUserPasswordRequest request, CancellationToken cancellationToken);

    IReadOnlyList<string> GetAssignableRoles();
}
