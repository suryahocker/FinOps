namespace FinOps.Domain.Common;

/// <summary>
/// Marks an entity whose changes are written to the audit log by the SaveChanges interceptor,
/// satisfying FR-AUD-001 without any service asking for it.
/// </summary>
public interface IAuditable
{
    string? CreatedBy { get; }

    DateTimeOffset CreatedAtUtc { get; }

    string? ModifiedBy { get; }

    DateTimeOffset? ModifiedAtUtc { get; }

    void SetCreated(string userId, DateTimeOffset whenUtc);

    void SetModified(string userId, DateTimeOffset whenUtc);
}
