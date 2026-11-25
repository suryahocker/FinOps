namespace FinOps.Domain.Common;

/// <summary>Base class for entities that record who created and last changed them.</summary>
public abstract class AuditableEntity : BaseEntity, IAuditable, IHasRowVersion
{
    public string? CreatedBy { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    public string? ModifiedBy { get; private set; }

    public DateTimeOffset? ModifiedAtUtc { get; private set; }

    public byte[]? RowVersion { get; private set; }

    public void SetCreated(string userId, DateTimeOffset whenUtc)
    {
        CreatedBy = userId;
        CreatedAtUtc = whenUtc;
    }

    public void SetModified(string userId, DateTimeOffset whenUtc)
    {
        ModifiedBy = userId;
        ModifiedAtUtc = whenUtc;
    }
}
