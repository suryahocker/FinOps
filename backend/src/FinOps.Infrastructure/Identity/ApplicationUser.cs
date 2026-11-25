using Microsoft.AspNetCore.Identity;

namespace FinOps.Infrastructure.Identity;

/// <summary>
/// The Identity user with the two fields FinOps adds: a display name and an active flag that
/// implements BR-006 (access is withdrawn, history is kept).
/// </summary>
public sealed class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset? LastLoginAtUtc { get; set; }
}
