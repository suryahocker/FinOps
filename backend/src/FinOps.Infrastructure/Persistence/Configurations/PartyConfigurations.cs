using FinOps.Domain.Accounting;
using FinOps.Domain.Banking;
using FinOps.Domain.Organization;
using FinOps.Domain.Payables;
using FinOps.Domain.Receivables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Customers");
        builder.HasKey(customer => customer.Id);

        builder.HasIndex(customer => new { customer.CompanyId, customer.CustomerCode })
            .IsUnique()
            .HasDatabaseName("UQ_Customers_Code");

        builder.Property(customer => customer.CustomerCode).HasMaxLength(FieldLengths.AccountCode).IsRequired();
        builder.Property(customer => customer.Name).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(customer => customer.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(customer => customer.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(customer => customer.RowVersion).IsRowVersion();

        builder.Ignore(customer => customer.DisplayName);

        builder.OwnsOne(customer => customer.Contact, PartyMapping.ConfigureContact);
        builder.OwnsOne(customer => customer.Address, PartyMapping.ConfigureAddress);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(customer => customer.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Customers_PaymentTerm",
            "[PaymentTermDays] >= 0"));
    }
}

internal sealed class VendorConfiguration : IEntityTypeConfiguration<Vendor>
{
    public void Configure(EntityTypeBuilder<Vendor> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Vendors");
        builder.HasKey(vendor => vendor.Id);

        builder.HasIndex(vendor => new { vendor.CompanyId, vendor.VendorCode })
            .IsUnique()
            .HasDatabaseName("UQ_Vendors_Code");

        builder.Property(vendor => vendor.VendorCode).HasMaxLength(FieldLengths.AccountCode).IsRequired();
        builder.Property(vendor => vendor.Name).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(vendor => vendor.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(vendor => vendor.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(vendor => vendor.RowVersion).IsRowVersion();

        builder.Ignore(vendor => vendor.DisplayName);

        builder.OwnsOne(vendor => vendor.Contact, PartyMapping.ConfigureContact);
        builder.OwnsOne(vendor => vendor.Address, PartyMapping.ConfigureAddress);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(vendor => vendor.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_Vendors_PaymentTerm",
            "[PaymentTermDays] >= 0"));
    }
}

internal sealed class BankAccountConfiguration : IEntityTypeConfiguration<BankAccount>
{
    public void Configure(EntityTypeBuilder<BankAccount> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("BankAccounts");
        builder.HasKey(account => account.Id);

        builder.HasIndex(account => new { account.CompanyId, account.AccountNumber })
            .IsUnique()
            .HasDatabaseName("UQ_BankAccounts_Number");

        builder.Property(account => account.AccountName).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(account => account.AccountNumber)
            .HasMaxLength(FieldLengths.BankAccountNumber)
            .IsRequired();

        builder.Property(account => account.BankName).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(account => account.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(account => account.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(account => account.RowVersion).IsRowVersion();

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(account => account.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(account => account.LedgerAccount)
            .WithMany()
            .HasForeignKey(account => account.LedgerAccountId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

/// <summary>Owned value object mapping shared by both party masters, declared once.</summary>
internal static class PartyMapping
{
    internal static void ConfigureContact<TOwner>(
        OwnedNavigationBuilder<TOwner, Domain.Common.ContactDetails> builder)
        where TOwner : class
    {
        builder.Property(contact => contact.ContactName).HasMaxLength(FieldLengths.Name).HasColumnName("ContactName");
        builder.Property(contact => contact.Email).HasMaxLength(FieldLengths.Email).HasColumnName("ContactEmail");
        builder.Property(contact => contact.Phone).HasMaxLength(FieldLengths.Phone).HasColumnName("ContactPhone");
    }

    internal static void ConfigureAddress<TOwner>(
        OwnedNavigationBuilder<TOwner, Domain.Common.PostalAddress> builder)
        where TOwner : class
    {
        builder.Property(address => address.Line1)
            .HasMaxLength(FieldLengths.AddressLine)
            .HasColumnName("AddressLine1");

        builder.Property(address => address.Line2)
            .HasMaxLength(FieldLengths.AddressLine)
            .HasColumnName("AddressLine2");

        builder.Property(address => address.City).HasMaxLength(FieldLengths.City).HasColumnName("City");
        builder.Property(address => address.Region).HasMaxLength(FieldLengths.Region).HasColumnName("Region");

        builder.Property(address => address.PostalCode)
            .HasMaxLength(FieldLengths.PostalCode)
            .HasColumnName("PostalCode");

        builder.Property(address => address.Country).HasMaxLength(FieldLengths.Country).HasColumnName("Country");
        builder.Ignore(address => address.HasValue);
        builder.Ignore(address => address.SingleLine);
    }
}
