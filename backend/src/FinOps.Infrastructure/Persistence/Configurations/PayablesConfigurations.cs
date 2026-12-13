using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using FinOps.Domain.Payables;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class VendorBillConfiguration : IEntityTypeConfiguration<VendorBill>
{
    public void Configure(EntityTypeBuilder<VendorBill> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("VendorBills");
        builder.HasKey(bill => bill.Id);

        builder.HasIndex(bill => new { bill.CompanyId, bill.DocumentNumber })
            .IsUnique()
            .HasDatabaseName("UQ_VendorBills_Number");

        builder.HasIndex(bill => new { bill.VendorId, bill.Status })
            .HasDatabaseName("IX_VendorBills_VendorStatus");

        builder.HasIndex(bill => bill.DueDate)
            .HasFilter("[Status] IN (1, 2)")
            .HasDatabaseName("IX_VendorBills_Due");

        builder.Property(bill => bill.DocumentNumber).HasMaxLength(FieldLengths.DocumentNumber).IsRequired();
        builder.Property(bill => bill.Description).HasMaxLength(FieldLengths.Description).IsRequired();
        builder.Property(bill => bill.Reference).HasMaxLength(FieldLengths.Reference);
        builder.Property(bill => bill.VoidReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(bill => bill.Status).HasConversion<byte>();
        builder.Property(bill => bill.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(bill => bill.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(bill => bill.RowVersion).IsRowVersion();

        builder.Ignore(bill => bill.OutstandingAmount);
        builder.Ignore(bill => bill.IsDraft);
        builder.Ignore(bill => bill.IsVoided);
        builder.Ignore(bill => bill.IsSettled);
        builder.Ignore(bill => bill.IsPosted);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(bill => bill.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(bill => bill.Vendor)
            .WithMany()
            .HasForeignKey(bill => bill.VendorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<FiscalPeriod>()
            .WithMany()
            .HasForeignKey(bill => bill.FiscalPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(bill => bill.JournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(bill => bill.Lines)
            .WithOne(line => line.VendorBill!)
            .HasForeignKey(line => line.VendorBillId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(bill => bill.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_VendorBills_Status", "[Status] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_VendorBills_Total", "[TotalAmount] >= 0");
            table.HasCheckConstraint("CK_VendorBills_Dates", "[DueDate] >= [DocumentDate]");
            table.HasCheckConstraint(
                "CK_VendorBills_Allocated",
                "[AllocatedAmount] >= 0 AND [AllocatedAmount] <= [TotalAmount]");
            table.HasCheckConstraint(
                "CK_VendorBills_Posted",
                "[Status] = 0 OR [JournalId] IS NOT NULL");
        });
    }
}

internal sealed class VendorBillLineConfiguration : IEntityTypeConfiguration<VendorBillLine>
{
    public void Configure(EntityTypeBuilder<VendorBillLine> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("VendorBillLines");
        builder.HasKey(line => line.Id);

        builder.HasIndex(line => new { line.VendorBillId, line.LineNumber })
            .IsUnique()
            .HasDatabaseName("UQ_VendorBillLines_Line");

        builder.HasIndex(line => line.AccountId).HasDatabaseName("IX_VendorBillLines_Account");

        builder.Property(line => line.Description).HasMaxLength(FieldLengths.Description).IsRequired();
        builder.Property(line => line.Quantity).HasPrecision(18, 4);

        builder.HasOne(line => line.Account)
            .WithMany()
            .HasForeignKey(line => line.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_VendorBillLines_Amounts",
            "[Quantity] > 0 AND [UnitPrice] >= 0 AND [Amount] >= 0"));
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Payments");
        builder.HasKey(payment => payment.Id);

        builder.HasIndex(payment => new { payment.CompanyId, payment.PaymentNumber })
            .IsUnique()
            .HasDatabaseName("UQ_Payments_Number");

        builder.HasIndex(payment => new { payment.Status, payment.PaymentDate })
            .HasDatabaseName("IX_Payments_StatusDate");

        builder.HasIndex(payment => payment.VendorId).HasDatabaseName("IX_Payments_Vendor");
        builder.HasIndex(payment => payment.CreatedBy).HasDatabaseName("IX_Payments_CreatedBy");

        builder.Property(payment => payment.PaymentNumber).HasMaxLength(FieldLengths.DocumentNumber).IsRequired();
        builder.Property(payment => payment.Reference).HasMaxLength(FieldLengths.Reference);
        builder.Property(payment => payment.Notes).HasMaxLength(FieldLengths.Description);
        builder.Property(payment => payment.RejectionReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(payment => payment.VoidReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(payment => payment.Status).HasConversion<byte>();

        foreach (var userColumn in new[] { "CreatedBy", "ModifiedBy", "SubmittedBy", "ApprovedBy", "PostedBy" })
        {
            builder.Property(userColumn).HasMaxLength(FieldLengths.UserId);
        }

        builder.Property(payment => payment.RowVersion).IsRowVersion();

        builder.Ignore(payment => payment.IsDraft);
        builder.Ignore(payment => payment.IsPosted);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(payment => payment.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.Vendor)
            .WithMany()
            .HasForeignKey(payment => payment.VendorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.BankAccount)
            .WithMany()
            .HasForeignKey(payment => payment.BankAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(payment => payment.FiscalPeriod)
            .WithMany()
            .HasForeignKey(payment => payment.FiscalPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(payment => payment.JournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(payment => payment.Allocations)
            .WithOne()
            .HasForeignKey(allocation => allocation.PaymentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(payment => payment.Allocations).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Payments_Status", "[Status] BETWEEN 0 AND 4");
            table.HasCheckConstraint("CK_Payments_Amount", "[Amount] >= 0");

            // BR-003 applied to payments: the preparer can never release the money.
            table.HasCheckConstraint(
                "CK_Payments_NoSelfApproval",
                "[ApprovedBy] IS NULL OR [ApprovedBy] <> [CreatedBy]");

            // A posted payment must carry its approver, its poster and its journal.
            table.HasCheckConstraint(
                "CK_Payments_PostStamp",
                "([Status] <> 3) OR ([ApprovedBy] IS NOT NULL AND [PostedBy] IS NOT NULL " +
                "AND [PostedAtUtc] IS NOT NULL AND [JournalId] IS NOT NULL)");
        });
    }
}

internal sealed class PaymentAllocationConfiguration : IEntityTypeConfiguration<PaymentAllocation>
{
    public void Configure(EntityTypeBuilder<PaymentAllocation> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("PaymentAllocations");
        builder.HasKey(allocation => allocation.Id);

        builder.HasIndex(allocation => new { allocation.PaymentId, allocation.VendorBillId })
            .IsUnique()
            .HasDatabaseName("UQ_PaymentAllocations_Pair");

        builder.HasOne(allocation => allocation.VendorBill)
            .WithMany()
            .HasForeignKey(allocation => allocation.VendorBillId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_PaymentAllocations_Amount",
            "[AllocatedAmount] > 0"));
    }
}
