namespace FinOps.Shared.Contracts;

/// <summary>
/// Shape of every failure response. Mirrors ProblemDetails with an added machine-readable code
/// and a field-level error dictionary.
/// </summary>
public sealed class ApiErrorResponse
{
    public string Title { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public int Status { get; init; }

    public string? Detail { get; init; }

    public string? TraceId { get; init; }

    public IDictionary<string, string[]>? Errors { get; init; }
}
