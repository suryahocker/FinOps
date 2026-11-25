namespace FinOps.Shared.Messages;

/// <summary>
/// Stable machine-readable codes returned in the ProblemDetails payload so the Angular client
/// can branch on a code instead of parsing prose.
/// </summary>
public static class ErrorCodes
{
    public const string Validation = "validation_failed";
    public const string NotFound = "not_found";
    public const string Conflict = "conflict";
    public const string BusinessRule = "business_rule_violated";
    public const string Forbidden = "forbidden";
    public const string Unauthorized = "unauthorized";
    public const string Concurrency = "concurrency_conflict";
    public const string Unexpected = "unexpected_error";
}
