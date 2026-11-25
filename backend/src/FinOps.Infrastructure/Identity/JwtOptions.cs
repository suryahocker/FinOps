namespace FinOps.Infrastructure.Identity;

/// <summary>Bound from the Jwt configuration section.</summary>
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "FinOps";

    public string Audience { get; set; } = "FinOpsClient";

    public string SigningKey { get; set; } = string.Empty;

    /// <summary>
    /// Eight hours by design: one working day, which removes the need for refresh-token rotation
    /// in the MVP.
    /// </summary>
    public int AccessTokenHours { get; set; } = 8;
}
