using System.Security.Claims;
using FinOps.Application.Common.Abstractions;

namespace FinOps.API.Services;

/// <summary>
/// Resolves the signed-in user from the request's JWT claims. This is the only place the
/// application learns who is calling.
/// </summary>
internal sealed class CurrentUserService : ICurrentUser
{
    private const string SystemUserName = "system";

    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor) =>
        _httpContextAccessor = httpContextAccessor;

    public string? UserId
    {
        get { return FindClaim(ClaimTypes.NameIdentifier) ?? FindClaim("sub"); }
    }

    public string UserName
    {
        get { return FindClaim(ClaimTypes.Name) ?? Email ?? SystemUserName; }
    }

    public string? Email
    {
        get { return FindClaim(ClaimTypes.Email); }
    }

    public IReadOnlyList<string> Roles
    {
        get
        {
            return Principal?.FindAll(ClaimTypes.Role).Select(claim => claim.Value).ToArray() ?? Array.Empty<string>();
        }
    }

    public string? IpAddress
    {
        get { return _httpContextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString(); }
    }

    public bool IsAuthenticated
    {
        get { return Principal?.Identity?.IsAuthenticated ?? false; }
    }

    private ClaimsPrincipal? Principal
    {
        get { return _httpContextAccessor.HttpContext?.User; }
    }

    public bool IsInRole(string role)
    {
        return !string.IsNullOrWhiteSpace(role) && (Principal?.IsInRole(role) ?? false);
    }

    public string RequireUserId()
    {
        return UserId ?? throw new UnauthorizedException(ErrorMessages.InvalidCredentials);
    }

    private string? FindClaim(string claimType)
    {
        return Principal?.FindFirst(claimType)?.Value;
    }
}
