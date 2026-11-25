using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Accounting;

/// <summary>
/// The business rules that make this an accounting system. These run against the aggregate with
/// no database and no mocks, because the rules are pure.
/// </summary>
public sealed class JournalTests
{
    private const string Creator = "user-creator";
    private const string Approver = "user-approver";

    private static readonly DateOnly JournalDate = new(2026, 3, 15);
    private static readonly DateTimeOffset Now = new(2026, 3, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Submit_balanced_journal_moves_it_to_submitted()
    {
        var journal = CreateBalancedDraft();

        journal.Submit(Creator, Now);

        journal.Status.Should().Be(JournalStatus.Submitted);
        journal.SubmittedBy.Should().Be(Creator);
    }

    [Fact]
    public void Submit_unbalanced_journal_is_refused()
    {
        var journal = CreateDraft();
        journal.ReplaceLines(new[]
        {
            (AccountId: 1, Debit: 100m, Credit: 0m, Description: (string?)null),
            (AccountId: 2, Debit: 0m, Credit: 90m, Description: (string?)null)
        });

        var submit = () => journal.Submit(Creator, Now);

        submit.Should().Throw<BusinessRuleException>().WithMessage("*do not equal*");
    }

    [Fact]
    public void Submit_journal_with_one_line_is_refused()
    {
        var journal = CreateDraft();
        journal.AddLine(1, 100m, 0m, null);

        var submit = () => journal.Submit(Creator, Now);

        submit.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Line_carrying_both_a_debit_and_a_credit_is_refused()
    {
        var journal = CreateDraft();

        var addLine = () => journal.AddLine(1, 100m, 100m, null);

        addLine.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Creator_cannot_approve_their_own_journal()
    {
        var journal = CreateSubmittedJournal();

        var approve = () => journal.Approve(Creator, Now);

        approve.Should().Throw<SelfApprovalNotAllowed>();
        journal.Status.Should().Be(JournalStatus.Submitted);
    }

    [Fact]
    public void Another_user_can_approve_a_submitted_journal()
    {
        var journal = CreateSubmittedJournal();

        journal.Approve(Approver, Now);

        journal.Status.Should().Be(JournalStatus.Approved);
        journal.ApprovedBy.Should().Be(Approver);
    }

    [Fact]
    public void Reject_returns_the_journal_to_draft_and_keeps_the_reason()
    {
        var journal = CreateSubmittedJournal();

        journal.Reject(Approver, "Wrong account", Now);

        journal.Status.Should().Be(JournalStatus.Draft);
        journal.RejectionReason.Should().Be("Wrong account");
        journal.SubmittedBy.Should().BeNull();
    }

    [Fact]
    public void Reject_without_a_reason_is_refused()
    {
        var journal = CreateSubmittedJournal();

        var reject = () => journal.Reject(Approver, "   ", Now);

        reject.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Approved_journal_posts_into_an_open_period()
    {
        var journal = CreateApprovedJournal();
        var period = CreateOpenPeriod();

        journal.Post(Approver, Now, period);

        journal.Status.Should().Be(JournalStatus.Posted);
        journal.PostedBy.Should().Be(Approver);
    }

    [Fact]
    public void Posting_into_a_closed_period_is_refused()
    {
        var journal = CreateApprovedJournal();
        var period = CreateOpenPeriod();
        period.Close(Approver, Now);

        var post = () => journal.Post(Approver, Now, period);

        post.Should().Throw<BusinessRuleException>().WithMessage("*closed*");
        journal.Status.Should().Be(JournalStatus.Approved);
    }

    [Fact]
    public void Submitted_journal_cannot_be_posted_without_approval()
    {
        var journal = CreateSubmittedJournal();

        var post = () => journal.Post(Approver, Now, CreateOpenPeriod());

        post.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Posted_journal_cannot_be_edited()
    {
        var journal = CreatePostedJournal();

        var edit = () => journal.UpdateHeader(JournalDate, PeriodId, "Changed", null);

        edit.Should().Throw<ConflictException>().WithMessage("*can no longer be edited*");
    }

    [Fact]
    public void Reversal_swaps_debits_and_credits_and_links_both_journals()
    {
        var journal = CreatePostedJournal();
        var period = CreateOpenPeriod();

        var reversal = journal.CreateReversal("JE-2026-0002", JournalDate, period, "Wrong period", Approver, Now);
        journal.LinkReversal(99);

        reversal.Status.Should().Be(JournalStatus.Posted);
        reversal.Source.Should().Be(JournalSource.Reversal);
        reversal.ReversalOfJournalId.Should().Be(journal.Id);
        reversal.TotalDebit.Should().Be(journal.TotalCredit);
        reversal.Lines.Should().HaveCount(journal.Lines.Count);
        reversal.Lines[0].Credit.Should().Be(journal.Lines[0].Debit);
        reversal.Lines[0].Debit.Should().Be(journal.Lines[0].Credit);
        journal.ReversedByJournalId.Should().Be(99);
    }

    [Fact]
    public void Only_a_posted_journal_can_be_reversed()
    {
        var journal = CreateApprovedJournal();

        var reverse = () => journal.CreateReversal(
            "JE-2026-0002", JournalDate, CreateOpenPeriod(), "Reason", Approver, Now);

        reverse.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_journal_cannot_be_reversed_twice()
    {
        var journal = CreatePostedJournal();
        journal.LinkReversal(99);

        var reverse = () => journal.CreateReversal(
            "JE-2026-0003", JournalDate, CreateOpenPeriod(), "Reason", Approver, Now);

        reverse.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Reversal_requires_a_reason()
    {
        var journal = CreatePostedJournal();

        var reverse = () => journal.CreateReversal(
            "JE-2026-0002", JournalDate, CreateOpenPeriod(), "  ", Approver, Now);

        reverse.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Totals_are_recalculated_whenever_lines_change()
    {
        var journal = CreateDraft();

        journal.ReplaceLines(new[]
        {
            (AccountId: 1, Debit: 60.25m, Credit: 0m, Description: (string?)null),
            (AccountId: 2, Debit: 39.75m, Credit: 0m, Description: (string?)null),
            (AccountId: 3, Debit: 0m, Credit: 100m, Description: (string?)null)
        });

        journal.TotalDebit.Should().Be(100m);
        journal.TotalCredit.Should().Be(100m);
        journal.IsBalanced.Should().BeTrue();
    }

    // An in-memory FiscalPeriod has Id 0 because it was never persisted, so the journal is
    // created against that same id: Post verifies the period it is handed is the journal's own.
    private const int PeriodId = 0;

    private static Journal CreateDraft()
    {
        return Journal.CreateDraft(1, "JE-2026-0001", JournalDate, PeriodId, "Test journal", "REF-1");
    }

    private static Journal CreateBalancedDraft()
    {
        var journal = CreateDraft();
        journal.ReplaceLines(new[]
        {
            (AccountId: 1, Debit: 100m, Credit: 0m, Description: (string?)null),
            (AccountId: 2, Debit: 0m, Credit: 100m, Description: (string?)null)
        });

        return journal;
    }

    private static Journal CreateSubmittedJournal()
    {
        var journal = CreateBalancedDraft();
        journal.SetCreated(Creator, Now);
        journal.Submit(Creator, Now);

        return journal;
    }

    private static Journal CreateApprovedJournal()
    {
        var journal = CreateSubmittedJournal();
        journal.Approve(Approver, Now);

        return journal;
    }

    private static Journal CreatePostedJournal()
    {
        var journal = CreateApprovedJournal();
        journal.Post(Approver, Now, CreateOpenPeriod());

        return journal;
    }

    private static FiscalPeriod CreateOpenPeriod()
    {
        return FiscalYear.CreateWithMonthlyPeriods(1, 2026, 1).Periods.First(period => period.PeriodNumber == 3);
    }
}
