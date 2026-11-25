using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class ChartOfAccountConfiguration : IEntityTypeConfiguration<ChartOfAccount>
{
    public void Configure(EntityTypeBuilder<ChartOfAccount> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("ChartOfAccounts");
        builder.HasKey(account => account.Id);

        builder.HasIndex(account => new { account.CompanyId, account.AccountCode })
            .IsUnique()
            .HasDatabaseName("UQ_ChartOfAccounts_Code");

        builder.HasIndex(account => new { account.AccountType, account.IsActive })
            .HasDatabaseName("IX_ChartOfAccounts_TypeActive");

        builder.Property(account => account.AccountCode).HasMaxLength(FieldLengths.AccountCode).IsRequired();
        builder.Property(account => account.Name).HasMaxLength(FieldLengths.Name).IsRequired();
        builder.Property(account => account.Description).HasMaxLength(FieldLengths.Description);
        builder.Property(account => account.AccountType).HasConversion<byte>();
        builder.Property(account => account.NormalBalance).HasConversion<byte>();
        builder.Property(account => account.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(account => account.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(account => account.RowVersion).IsRowVersion();

        builder.Ignore(account => account.DisplayName);
        builder.Ignore(account => account.IsProfitAndLossAccount);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(account => account.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(account => account.ParentAccount)
            .WithMany()
            .HasForeignKey(account => account.ParentAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_ChartOfAccounts_Type", "[AccountType] BETWEEN 1 AND 5");
            table.HasCheckConstraint("CK_ChartOfAccounts_NormalBalance", "[NormalBalance] IN (0, 1)");
            table.HasCheckConstraint(
                "CK_ChartOfAccounts_NotSelfParent",
                "[ParentAccountId] IS NULL OR [ParentAccountId] <> [Id]");

            // Asset and Expense are debit-normal; Liability, Equity and Revenue are credit-normal.
            table.HasCheckConstraint(
                "CK_ChartOfAccounts_BalanceMatchesType",
                "([AccountType] IN (1, 5) AND [NormalBalance] = 0) " +
                "OR ([AccountType] IN (2, 3, 4) AND [NormalBalance] = 1)");
        });
    }
}
