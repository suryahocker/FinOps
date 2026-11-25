namespace FinOps.Application.Common.Abstractions;

/// <summary>The signed-in user, resolved per request from the JWT.</summary>
public interface ICurrentUser
{
    string? UserId { get; }

    string UserName { get; }

    string? Email { get; }

    IReadOnlyList<string> Roles { get; }

    string? IpAddress { get; }

    bool IsAuthenticated { get; }

    bool IsInRole(string role);

    /// <summary>Returns the user id or throws UnauthorizedException, for write paths.</summary>
    string RequireUserId();
}
