using FinOps.Domain.Controls;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("AuditLogs");
        builder.HasKey(entry => entry.Id);

        builder.HasIndex(entry => new { entry.EntityType, entry.EntityId })
            .HasDatabaseName("IX_AuditLogs_Entity");

        builder.HasIndex(entry => entry.TimestampUtc)
            .IsDescending()
            .HasDatabaseName("IX_AuditLogs_Timestamp");

        builder.Property(entry => entry.UserId).HasMaxLength(FieldLengths.UserId);
        builder.Property(entry => entry.UserName).HasMaxLength(FieldLengths.Email).IsRequired();
        builder.Property(entry => entry.Action).HasMaxLength(FieldLengths.AuditAction).IsRequired();
        builder.Property(entry => entry.EntityType).HasMaxLength(FieldLengths.AuditEntityType).IsRequired();
        builder.Property(entry => entry.EntityId).HasMaxLength(FieldLengths.AuditEntityId).IsRequired();
        builder.Property(entry => entry.IpAddress).HasMaxLength(FieldLengths.IpAddress);
    }
}

internal sealed class NumberSequenceConfiguration : IEntityTypeConfiguration<NumberSequence>
{
    public void Configure(EntityTypeBuilder<NumberSequence> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("NumberSequences");
        builder.HasKey(sequence => sequence.Id);

        builder.HasIndex(sequence => new { sequence.DocumentNumberType, sequence.Year })
            .IsUnique()
            .HasDatabaseName("UQ_NumberSequences_TypeYear");

        builder.Property(sequence => sequence.DocumentNumberType).HasConversion<byte>();

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_NumberSequences_LastNumber",
            "[LastNumber] >= 0"));
    }
}

/// <summary>
/// Read-only view over the Identity user table. Mapped with ToView so EF treats it as a query
/// source and leaves it out of migrations: Identity owns that schema.
/// </summary>
internal sealed class UserReferenceConfiguration : IEntityTypeConfiguration<UserReference>
{
    public void Configure(EntityTypeBuilder<UserReference> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToView("AspNetUsers");
        builder.HasKey(user => user.Id);

        builder.Property(user => user.Id).HasColumnName("Id");
        builder.Property(user => user.Email).HasColumnName("Email");
        builder.Property(user => user.FullName).HasColumnName("FullName");
        builder.Property(user => user.IsActive).HasColumnName("IsActive");
    }
}
