using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FinOps.Infrastructure.Persistence.Configurations;

internal sealed class JournalConfiguration : IEntityTypeConfiguration<Journal>
{
    public void Configure(EntityTypeBuilder<Journal> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Journals");
        builder.HasKey(journal => journal.Id);

        builder.HasIndex(journal => new { journal.CompanyId, journal.JournalNumber })
            .IsUnique()
            .HasDatabaseName("UQ_Journals_Number");

        // Carries the approval queue, the journal list and every ledger query.
        builder.HasIndex(journal => new { journal.Status, journal.JournalDate })
            .IncludeProperties(journal => new { journal.JournalNumber, journal.TotalDebit })
            .HasDatabaseName("IX_Journals_StatusDate");

        builder.HasIndex(journal => journal.FiscalPeriodId).HasDatabaseName("IX_Journals_Period");
        builder.HasIndex(journal => journal.CreatedBy).HasDatabaseName("IX_Journals_CreatedBy");

        builder.Property(journal => journal.JournalNumber)
            .HasMaxLength(FieldLengths.DocumentNumber)
            .IsRequired();

        builder.Property(journal => journal.Description).HasMaxLength(FieldLengths.Description).IsRequired();
        builder.Property(journal => journal.Reference).HasMaxLength(FieldLengths.Reference);
        builder.Property(journal => journal.RejectionReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(journal => journal.ReversalReason).HasMaxLength(FieldLengths.Reason);
        builder.Property(journal => journal.SourceDocumentType).HasMaxLength(FieldLengths.AuditEntityType);
        builder.Property(journal => journal.Status).HasConversion<byte>();
        builder.Property(journal => journal.Source).HasConversion<byte>();

        foreach (var userColumn in new[] { "CreatedBy", "ModifiedBy", "SubmittedBy", "ApprovedBy", "PostedBy", "RejectedBy" })
        {
            builder.Property(userColumn).HasMaxLength(FieldLengths.UserId);
        }

        builder.Property(journal => journal.RowVersion).IsRowVersion();

        builder.Ignore(journal => journal.IsSystemGenerated);
        builder.Ignore(journal => journal.IsBalanced);
        builder.Ignore(journal => journal.IsPosted);
        builder.Ignore(journal => journal.IsReversed);
        builder.Ignore(journal => journal.IsEditable);

        builder.HasOne<Company>()
            .WithMany()
            .HasForeignKey(journal => journal.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(journal => journal.FiscalPeriod)
            .WithMany()
            .HasForeignKey(journal => journal.FiscalPeriodId)
            .OnDelete(DeleteBehavior.Restrict);

        // Both reversal links must be NO ACTION: a cascade here would be a cycle.
        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(journal => journal.ReversalOfJournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Journal>()
            .WithMany()
            .HasForeignKey(journal => journal.ReversedByJournalId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(journal => journal.Lines)
            .WithOne(line => line.Journal!)
            .HasForeignKey(line => line.JournalId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Navigation(journal => journal.Lines).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.ToTable(table =>
        {
            table.HasCheckConstraint("CK_Journals_Status", "[Status] BETWEEN 0 AND 3");
            table.HasCheckConstraint("CK_Journals_Source", "[Source] BETWEEN 0 AND 6");
            table.HasCheckConstraint("CK_Journals_TotalsNotNegative", "[TotalDebit] >= 0 AND [TotalCredit] >= 0");

            // BR-001: anything beyond draft must balance.
            table.HasCheckConstraint("CK_Journals_Balanced", "[Status] = 0 OR [TotalDebit] = [TotalCredit]");
            table.HasCheckConstraint("CK_Journals_NonZero", "[Status] = 0 OR [TotalDebit] > 0");

            // BR-003: the creator can never be the approver.
            table.HasCheckConstraint(
                "CK_Journals_NoSelfApproval",
                "[ApprovedBy] IS NULL OR [ApprovedBy] <> [CreatedBy]");

            // A manual journal cannot reach Posted without an approver; a system journal may.
            table.HasCheckConstraint(
                "CK_Journals_ManualNeedsApprover",
                "[Source] <> 0 OR [Status] < 3 OR [ApprovedBy] IS NOT NULL");

            table.HasCheckConstraint(
                "CK_Journals_PostStamp",
                "([Status] = 3 AND [PostedBy] IS NOT NULL AND [PostedAtUtc] IS NOT NULL) " +
                "OR ([Status] <> 3 AND [PostedBy] IS NULL)");

            table.HasCheckConstraint(
                "CK_Journals_NotSelfReversal",
                "[ReversalOfJournalId] IS NULL OR [ReversalOfJournalId] <> [Id]");
        });
    }
}

internal sealed class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("JournalLines");
        builder.HasKey(line => line.Id);

        builder.HasIndex(line => new { line.JournalId, line.LineNumber })
            .IsUnique()
            .HasDatabaseName("UQ_JournalLines_Line");

        // Carries the account ledger, trial balance and profit and loss aggregates.
        builder.HasIndex(line => line.AccountId)
            .IncludeProperties(line => new { line.Debit, line.Credit })
            .HasDatabaseName("IX_JournalLines_Account");

        builder.Property(line => line.Description).HasMaxLength(FieldLengths.Description);

        builder.Ignore(line => line.SignedAmount);

        builder.HasOne(line => line.Account)
            .WithMany()
            .HasForeignKey(line => line.AccountId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.ToTable(table => table.HasCheckConstraint(
            "CK_JournalLines_OneSided",
            "[Debit] >= 0 AND [Credit] >= 0 " +
            "AND (([Debit] > 0 AND [Credit] = 0) OR ([Credit] > 0 AND [Debit] = 0))"));
    }
}
