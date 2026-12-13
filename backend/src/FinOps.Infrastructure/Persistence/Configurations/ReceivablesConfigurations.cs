using FinOps.Domain.Accounting;
using FinOps.Domain.Banking;
using FinOps.Domain.Organization;
using FinOps.Domain.Receivables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class CustomerInvoiceConfiguration : IEntityTypeConfiguration<CustomerInvoice>
{
    public void Configure(EntityTypeBuilder<CustomerInvoice> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CustomerInvoices");
        builder.HasKey(invoice => invoice.Id);

        builder.HasIndex(invoice => new { invoice.CompanyId, invoice.DocumentNumber })
            .IsUnique()
            .HasDatabaseName("UQ_CustomerInvoices_Number");

        builder.HasIndex(invoice => new { invoice.CustomerId, invoice.Status })
            .HasDatabaseName("IX_CustomerInvoices_CustomerStatus");

        // Carries the aging report and the overdue filter: only live documents can be overdue.
        builder.HasIndex(invoice => invoice.DueDate)
            .HasFilter("[Status] IN (1, 2)")
            .HasDatabaseName("IX_CustomerInvoices_Due");

        builder.Property(invoice => invoice.DocumentNumber).HasMaxLength(FieldLengths.DocumentNumber).IsRequired();
        builder.Property(invoice => invoice.Description).HasMaxLength(FieldLengths.Description).IsRequired();
        builder.Property(invoice => invoice.Reference).HasMaxLength(FieldLengths.Reference);
        builder.Property(invoice => invoice.VoidReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(invoice => invoice.Status).HasConversion<byte>();
        builder.Property(invoice => invoice.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(invoice => invoice.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(invoice => invoice.RowVersion).IsRowVersion();

        builder.Ignore(invoice => invoice.OutstandingAmount);
        builder.Ignore(invoice => invoice.IsDraft);
        builder.Ignore(invoice => invoice.IsVoided);
        builder.Ignore(invoice => invoice.IsSettled);
        builder.Ignore(invoice => invoice.IsPosted);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(invoice => invoice.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(invoice => invoice.Customer)
            .WithMany()
            .HasForeignKey(invoice => invoice.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FiscalPeriod>()
            .WithMany()
            .HasForeignKey(invoice => invoice.FiscalPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(invoice => invoice.JournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(invoice => invoice.Lines)
            .WithOne(line => line.CustomerInvoice!)
            .HasForeignKey(line => line.CustomerInvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(invoice => invoice.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_CustomerInvoices_Status", "[Status] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_CustomerInvoices_Total", "[TotalAmount] >= 0");
            table.HasCheckConstraint("CK_CustomerInvoices_Dates", "[DueDate] >= [DocumentDate]");

            // Decision Q-06: over-allocation is impossible at the storage layer.
            table.HasCheckConstraint(
                "CK_CustomerInvoices_Allocated",
                "[AllocatedAmount] >= 0 AND [AllocatedAmount] <= [TotalAmount]");

            // An issued invoice must carry the journal it posted.
            table.HasCheckConstraint(
                "CK_CustomerInvoices_Posted",
                "[Status] = 0 OR [JournalId] IS NOT NULL");
        });
    }
}

internal sealed class CustomerInvoiceLineConfiguration : IEntityTypeConfiguration<CustomerInvoiceLine>
{
    public void Configure(EntityTypeBuilder<CustomerInvoiceLine> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("CustomerInvoiceLines");
        builder.HasKey(line => line.Id);

        builder.HasIndex(line => new { line.CustomerInvoiceId, line.LineNumber })
            .IsUnique()
            .HasDatabaseName("UQ_CustomerInvoiceLines_Line");

        builder.HasIndex(line => line.AccountId).HasDatabaseName("IX_CustomerInvoiceLines_Account");

        builder.Property(line => line.Description).HasMaxLength(FieldLengths.Description).IsRequired();
        builder.Property(line => line.Quantity).HasPrecision(18, 4);

        builder.HasOne(line => line.Account)
            .WithMany()
            .HasForeignKey(line => line.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_CustomerInvoiceLines_Amounts",
            "[Quantity] > 0 AND [UnitPrice] >= 0 AND [Amount] >= 0"));
    }
}

internal sealed class ReceiptConfiguration : IEntityTypeConfiguration<Receipt>
{
    public void Configure(EntityTypeBuilder<Receipt> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Receipts");
        builder.HasKey(receipt => receipt.Id);

        builder.HasIndex(receipt => new { receipt.CompanyId, receipt.ReceiptNumber })
            .IsUnique()
            .HasDatabaseName("UQ_Receipts_Number");

        builder.HasIndex(receipt => new { receipt.CustomerId, receipt.ReceiptDate })
            .HasDatabaseName("IX_Receipts_CustomerDate");

        builder.Property(receipt => receipt.ReceiptNumber).HasMaxLength(FieldLengths.DocumentNumber).IsRequired();
        builder.Property(receipt => receipt.Reference).HasMaxLength(FieldLengths.Reference);
        builder.Property(receipt => receipt.Notes).HasMaxLength(FieldLengths.Description);
        builder.Property(receipt => receipt.VoidReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(receipt => receipt.Status).HasConversion<byte>();
        builder.Property(receipt => receipt.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(receipt => receipt.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(receipt => receipt.RowVersion).IsRowVersion();

        builder.Ignore(receipt => receipt.UnallocatedAmount);
        builder.Ignore(receipt => receipt.IsVoided);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(receipt => receipt.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(receipt => receipt.Customer)
            .WithMany()
            .HasForeignKey(receipt => receipt.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(receipt => receipt.BankAccount)
            .WithMany()
            .HasForeignKey(receipt => receipt.BankAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FiscalPeriod>()
            .WithMany()
            .HasForeignKey(receipt => receipt.FiscalPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(receipt => receipt.JournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(receipt => receipt.Allocations)
            .WithOne()
            .HasForeignKey(allocation => allocation.ReceiptId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(receipt => receipt.Allocations).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Receipts_Status", "[Status] IN (0, 1)");
            table.HasCheckConstraint("CK_Receipts_Amount", "[Amount] > 0");
            table.HasCheckConstraint(
                "CK_Receipts_Allocated",
                "[AllocatedAmount] >= 0 AND [AllocatedAmount] <= [Amount]");
        });
    }
}

internal sealed class ReceiptAllocationConfiguration : IEntityTypeConfiguration<ReceiptAllocation>
{
    public void Configure(EntityTypeBuilder<ReceiptAllocation> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ReceiptAllocations");
        builder.HasKey(allocation => allocation.Id);

        // One row per receipt-and-invoice pair: a pair cannot be allocated twice.
        builder.HasIndex(allocation => new { allocation.ReceiptId, allocation.CustomerInvoiceId })
            .IsUnique()
            .HasDatabaseName("UQ_ReceiptAllocations_Pair");

        builder.HasOne(allocation => allocation.CustomerInvoice)
            .WithMany()
            .HasForeignKey(allocation => allocation.CustomerInvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_ReceiptAllocations_Amount",
            "[AllocatedAmount] > 0"));
    }
}
