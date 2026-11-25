using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using FinOps.Application.Common.Abstractions;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace FinOps.Infrastructure.Identity;

internal sealed class JwtTokenService : IJwtTokenService
{
    private readonly JwtOptions _options;
    private readonly IDateTimeProvider _dateTimeProvider;

    public JwtTokenService(IOptions<JwtOptions> options, IDateTimeProvider dateTimeProvider)
    {
        ArgumentNullException.ThrowIfNull(options);

        _options = options.Value;
        _dateTimeProvider = dateTimeProvider;
    }

    public (string Token, DateTimeOffset ExpiresAtUtc) CreateAccessToken(
        string userId,
        string email,
        string fullName,
        IReadOnlyList<string> roles)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        ArgumentNullException.ThrowIfNull(roles);

        var expiresAtUtc = _dateTimeProvider.UtcNow.AddHours(_options.AccessTokenHours);
        var signingKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_options.SigningKey));

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Subject, userId),
            new(JwtRegisteredClaimNames.JwtId, Guid.NewGuid().ToString()),
            new(ClaimTypes.NameIdentifier, userId),
            new(ClaimTypes.Email, email ?? string.Empty),
            new(ClaimTypes.Name, string.IsNullOrWhiteSpace(fullName) ? email ?? userId : fullName)
        };

        claims.AddRange(roles.Select(role => new Claim(ClaimTypes.Role, role)));

        var token = new JwtSecurityToken(
            issuer: _options.Issuer,
            audience: _options.Audience,
            claims: claims,
            notBefore: _dateTimeProvider.UtcNow.UtcDateTime,
            expires: expiresAtUtc.UtcDateTime,
            signingCredentials: new SigningCredentials(signingKey, SecurityAlgorithms.HmacSha256));

        return (new JwtSecurityTokenHandler().WriteToken(token), expiresAtUtc);
    }

    private static class JwtRegisteredClaimNames
    {
        internal const string Subject = "sub";
        internal const string JwtId = "jti";
    }
}
