using FinOps.Domain.Accounting;
using FinOps.Domain.Banking;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class BankTransactionConfiguration : IEntityTypeConfiguration<BankTransaction>
{
    public void Configure(EntityTypeBuilder<BankTransaction> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("BankTransactions");
        builder.HasKey(transaction => transaction.Id);

        builder.HasIndex(transaction => new { transaction.BankAccountId, transaction.TransactionDate })
            .HasDatabaseName("IX_BankTransactions_AccountDate");

        builder.Property(transaction => transaction.Description).HasMaxLength(FieldLengths.Description).IsRequired();
        builder.Property(transaction => transaction.Reference).HasMaxLength(FieldLengths.Reference);
        builder.Property(transaction => transaction.VoidReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(transaction => transaction.TransactionType).HasConversion<byte>();
        builder.Property(transaction => transaction.Status).HasConversion<byte>();
        builder.Property(transaction => transaction.CreatedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(transaction => transaction.ModifiedBy).HasMaxLength(FieldLengths.UserId);
        builder.Property(transaction => transaction.RowVersion).IsRowVersion();

        builder.Ignore(transaction => transaction.IsTransfer);
        builder.Ignore(transaction => transaction.SignedAmount);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(transaction => transaction.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.BankAccount)
            .WithMany()
            .HasForeignKey(transaction => transaction.BankAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.CounterBankAccount)
            .WithMany()
            .HasForeignKey(transaction => transaction.CounterBankAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.CounterAccount)
            .WithMany()
            .HasForeignKey(transaction => transaction.CounterAccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(transaction => transaction.FiscalPeriod)
            .WithMany()
            .HasForeignKey(transaction => transaction.FiscalPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(transaction => transaction.JournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_BankTransactions_Amount", "[Amount] > 0");
            table.HasCheckConstraint("CK_BankTransactions_Type", "[TransactionType] BETWEEN 1 AND 3");
            table.HasCheckConstraint("CK_BankTransactions_Status", "[Status] IN (0, 1)");

            // A deposit or withdrawal needs a ledger counterpart; a transfer needs a second bank
            // account and no ledger counterpart. Neither may carry both.
            table.HasCheckConstraint(
                "CK_BankTransactions_Counterpart",
                "([TransactionType] = 3 AND [CounterBankAccountId] IS NOT NULL AND [CounterAccountId] IS NULL) " +
                "OR ([TransactionType] <> 3 AND [CounterAccountId] IS NOT NULL AND [CounterBankAccountId] IS NULL)");

            table.HasCheckConstraint(
                "CK_BankTransactions_NotSelfTransfer",
                "[CounterBankAccountId] IS NULL OR [CounterBankAccountId] <> [BankAccountId]");
        });
    }
}
