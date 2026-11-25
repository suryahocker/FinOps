using FinOps.Application.Modules.Users.Dtos;

namespace FinOps.Application.Modules.Users;

/// <summary>Hand-written mapping: explicit, debuggable and free of runtime surprises.</summary>
internal static class UserMapping
{
    internal static UserDto ToDto(this IdentityUserRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return new UserDto(
            record.Id,
            record.Email,
            record.FullName,
            record.IsActive,
            record.LastLoginAtUtc,
            record.Roles);
    }
}
