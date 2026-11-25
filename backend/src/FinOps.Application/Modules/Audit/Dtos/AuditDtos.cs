namespace FinOps.Application.Modules.Audit.Dtos;

public sealed record AuditLogDto(
    int Id,
    string? UserId,
    string UserName,
    string Action,
    string EntityType,
    string EntityId,
    string? OldValues,
    string? NewValues,
    string? IpAddress,
    DateTimeOffset TimestampUtc);

public sealed class AuditLogQuery : PagedQuery
{
    public string? EntityType { get; set; }

    public string? EntityId { get; set; }

    public string? UserId { get; set; }

    public string? Action { get; set; }

    public DateOnly? FromDate { get; set; }

    public DateOnly? ToDate { get; set; }
}
