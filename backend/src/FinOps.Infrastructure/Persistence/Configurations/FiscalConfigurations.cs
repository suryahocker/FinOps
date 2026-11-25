using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class FiscalYearConfiguration : IEntityTypeConfiguration<FiscalYear>
{
    public void Configure(EntityTypeBuilder<FiscalYear> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("FiscalYears");
        builder.HasKey(year => year.Id);

        builder.HasIndex(year => new { year.CompanyId, year.Year })
            .IsUnique()
            .HasDatabaseName("UQ_FiscalYears_CompanyYear");

        builder.Property(year => year.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(year => year.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(year => year.RowVersion).IsRowVersion();

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(year => year.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(year => year.Periods)
            .WithOne(period => period.FiscalYear!)
            .HasForeignKey(period => period.FiscalYearId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(year => year.Periods).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_FiscalYears_Dates",
            "[EndDate] >= [StartDate]"));
    }
}

internal sealed class FiscalPeriodConfiguration : IEntityTypeConfiguration<FiscalPeriod>
{
    public void Configure(EntityTypeBuilder<FiscalPeriod> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("FiscalPeriods");
        builder.HasKey(period => period.Id);

        builder.HasIndex(period => new { period.FiscalYearId, period.PeriodNumber })
            .IsUnique()
            .HasDatabaseName("UQ_FiscalPeriods_YearPeriod");

        builder.HasIndex(period => new { period.StartDate, period.EndDate })
            .HasDatabaseName("IX_FiscalPeriods_Range");

        builder.Property(period => period.Status).HasConversion<byte>();
        builder.Property(period => period.ClosedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(period => period.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(period => period.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(period => period.RowVersion).IsRowVersion();

        builder.Ignore(period => period.Label);
        builder.Ignore(period => period.IsOpen);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_FiscalPeriods_Number", "[PeriodNumber] BETWEEN 1 AND 12");
            table.HasCheckConstraint("CK_FiscalPeriods_Dates", "[EndDate] >= [StartDate]");
            table.HasCheckConstraint("CK_FiscalPeriods_Status", "[Status] IN (0, 1)");
            table.HasCheckConstraint(
                "CK_FiscalPeriods_Close",
                "[Status] = 0 OR ([ClosedBy] IS NOT NULL AND [ClosedAtUtc] IS NOT NULL)");
        });
    }
}
