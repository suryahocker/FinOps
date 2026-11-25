namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// Records events the SaveChanges interceptor cannot see: sign-in, sign-out, a blocked
/// self-approval attempt, a password reset.
/// </summary>
public interface IAuditWriter
{
    Task WriteAsync(
        string action,
        string entityType,
        string entityId,
        string? details,
        CancellationToken cancellationToken);
}
