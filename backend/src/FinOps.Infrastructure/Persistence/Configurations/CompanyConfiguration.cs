using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Companies");
        builder.HasKey(company => company.Id);

        builder.Property(company => company.Name).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(company => company.LegalName).HasMaxLength(FieldLengths.LegalName).IsRequired();
        builder.Property(company => company.TaxId).HasMaxLength(FieldLengths.TaxId);
        builder.Property(company => company.AddressLine1).HasMaxLength(FieldLengths.AddressLine);
        builder.Property(company => company.AddressLine2).HasMaxLength(FieldLengths.AddressLine);
        builder.Property(company => company.City).HasMaxLength(FieldLengths.City);
        builder.Property(company => company.Region).HasMaxLength(FieldLengths.Region);
        builder.Property(company => company.PostalCode).HasMaxLength(FieldLengths.PostalCode);
        builder.Property(company => company.Country).HasMaxLength(FieldLengths.Country);
        builder.Property(company => company.Email).HasMaxLength(FieldLengths.Email);
        builder.Property(company => company.Phone).HasMaxLength(FieldLengths.Phone);

        builder.Property(company => company.BaseCurrencyCode)
            .HasMaxLength(FieldLengths.CurrencyCode)
            .IsFixedLength()
            .IsRequired();

        builder.Property(company => company.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(company => company.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(company => company.RowVersion).IsRowVersion();

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Companies_StartMonth",
            "[FiscalYearStartMonth] BETWEEN 1 AND 12"));
    }
}
