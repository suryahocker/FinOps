using FinOps.Domain.Common;

namespace FinOps.Domain.Controls;

/// <summary>
/// An immutable audit record (FR-AUD-001, FR-AUD-002). Rows are written by the SaveChanges
/// interceptor and by explicit calls for non-entity events such as sign-in; nothing updates them.
/// </summary>
public sealed class AuditLog : BaseEntity, IAggregateRoot
{
    private AuditLog()
    {
    }

    public AuditLog(
        string? userId,
        string userName,
        string action,
        string entityType,
        string entityId,
        string? oldValues,
        string? newValues,
        string? ipAddress,
        DateTimeOffset timestampUtc)
    {
        UserId = userId;
        UserName = string.IsNullOrWhiteSpace(userName) ? "system" : userName;
        Action = action;
        EntityType = entityType;
        EntityId = entityId;
        OldValues = oldValues;
        NewValues = newValues;
        IpAddress = ipAddress;
        TimestampUtc = timestampUtc;
    }

    public string? UserId { get; private set; }

    public string UserName { get; private set; } = string.Empty;

    public string Action { get; private set; } = string.Empty;

    public string EntityType { get; private set; } = string.Empty;

    public string EntityId { get; private set; } = string.Empty;

    public string? OldValues { get; private set; }

    public string? NewValues { get; private set; }

    public string? IpAddress { get; private set; }

    public DateTimeOffset TimestampUtc { get; private set; }
}
