namespace FinOps.Shared.Constants;

/// <summary>Every configuration path used by the application, declared once.</summary>
public static class ConfigurationKeys
{
    public const string DefaultConnection = "ConnectionStrings:DefaultConnection";
    public const string JwtSection = "Jwt";
    public const string SeedSection = "Seed";
    public const string CorsAllowedOrigins = "Cors:AllowedOrigins";
    public const string CorsPolicyName = "FinOpsSpa";
}
