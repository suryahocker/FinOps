using System.Text.Json;
using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Common;
using FinOps.Domain.Controls;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace FinOps.Infrastructure.Persistence.Interceptors;

/// <summary>
/// Stamps created and modified metadata and writes an audit row for every change to an auditable
/// entity. This is what makes FR-AUD-001 impossible to forget: no service asks for auditing.
/// </summary>
internal sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private static readonly JsonSerializerOptions SerializerOptions = new() { WriteIndented = false };

    private static readonly string[] IgnoredProperties =
    {
        nameof(IHasRowVersion.RowVersion),
        nameof(IAuditable.CreatedAtUtc),
        nameof(IAuditable.ModifiedAtUtc)
    };

    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AuditSaveChangesInterceptor(ICurrentUser currentUser, IDateTimeProvider dateTimeProvider)
    {
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        if (eventData.Context is not null)
        {
            StampAndAudit(eventData.Context);
        }

        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result)
    {
        ArgumentNullException.ThrowIfNull(eventData);

        if (eventData.Context is not null)
        {
            StampAndAudit(eventData.Context);
        }

        return base.SavingChanges(eventData, result);
    }

    private void StampAndAudit(DbContext context)
    {
        var userId = _currentUser.UserId ?? "system";
        var userName = _currentUser.UserName;
        var timestamp = _dateTimeProvider.UtcNow;

        var auditableEntries = context.ChangeTracker
            .Entries<IAuditable>()
            .Where(entry => entry.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .ToList();

        var auditRows = new List<AuditLog>(auditableEntries.Count);

        foreach (var entry in auditableEntries)
        {
            StampMetadata(entry, userId, timestamp);
            auditRows.Add(BuildAuditRow(entry, userId, userName, timestamp));
        }

        if (auditRows.Count > 0)
        {
            context.Set<AuditLog>().AddRange(auditRows);
        }
    }

    private static void StampMetadata(EntityEntry<IAuditable> entry, string userId, DateTimeOffset timestamp)
    {
        switch (entry.State)
        {
            case EntityState.Added:
                entry.Entity.SetCreated(userId, timestamp);
                break;
            case EntityState.Modified:
                entry.Entity.SetModified(userId, timestamp);
                break;
            default:
                break;
        }
    }

    private AuditLog BuildAuditRow(
        EntityEntry<IAuditable> entry,
        string userId,
        string userName,
        DateTimeOffset timestamp)
    {
        var action = entry.State switch
        {
            EntityState.Added => AuditAction.Created,
            EntityState.Deleted => AuditAction.Deleted,
            _ => AuditAction.Updated
        };

        var (oldValues, newValues) = CaptureValues(entry);

        return new AuditLog(
            _currentUser.UserId,
            userName,
            action,
            entry.Entity.GetType().Name,
            ResolveEntityKey(entry),
            oldValues,
            newValues,
            _currentUser.IpAddress,
            timestamp);
    }

    private static (string? OldValues, string? NewValues) CaptureValues(EntityEntry<IAuditable> entry)
    {
        var oldValues = new Dictionary<string, object?>(StringComparer.Ordinal);
        var newValues = new Dictionary<string, object?>(StringComparer.Ordinal);

        var trackedProperties = entry.Properties
            .Where(property => property.Metadata.Name is { } name && !IgnoredProperties.Contains(name));

        foreach (var property in trackedProperties)
        {
            var name = property.Metadata.Name;

            switch (entry.State)
            {
                case EntityState.Added:
                    newValues[name] = property.CurrentValue;
                    break;
                case EntityState.Deleted:
                    oldValues[name] = property.OriginalValue;
                    break;
                case EntityState.Modified when property.IsModified:
                    oldValues[name] = property.OriginalValue;
                    newValues[name] = property.CurrentValue;
                    break;
                default:
                    break;
            }
        }

        return (Serialize(oldValues), Serialize(newValues));
    }

    private static string? Serialize(Dictionary<string, object?> values)
    {
        return values.Count == 0 ? null : JsonSerializer.Serialize(values, SerializerOptions);
    }

    private static string ResolveEntityKey(EntityEntry entry)
    {
        var keyProperty = entry.Properties.FirstOrDefault(property => property.Metadata.IsPrimaryKey());
        return keyProperty?.CurrentValue?.ToString() ?? string.Empty;
    }
}
