using FinOps.Domain.Receivables;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Receivables;

/// <summary>
/// The allocation and lifecycle rules a settled document must hold (BR-007, decision Q-06).
/// These run against the aggregate with no database.
/// </summary>
public sealed class CustomerInvoiceTests
{
    private static readonly DateOnly InvoiceDate = new(2026, 12, 1);
    private static readonly DateOnly DueDate = new(2026, 12, 31);

    [Fact]
    public void Total_is_the_sum_of_its_lines()
    {
        var invoice = CreateDraft();

        invoice.ReplaceLines(new[]
        {
            (AccountId: 4000, Description: "Consulting", Quantity: 10m, UnitPrice: 150m),
            (AccountId: 4000, Description: "Support", Quantity: 2m, UnitPrice: 99.5m)
        });

        invoice.TotalAmount.Should().Be(1699m);
        invoice.Lines.Should().HaveCount(2);
        invoice.OutstandingAmount.Should().Be(1699m);
    }

    [Fact]
    public void A_due_date_before_the_document_date_is_refused()
    {
        var create = () => CustomerInvoice.CreateDraft(
            1, 1, "INV-2026-0001", InvoiceDate, InvoiceDate.AddDays(-1), 1, "Test", null);

        create.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void An_invoice_with_no_lines_is_refused()
    {
        var invoice = CreateDraft();

        var replace = () => invoice.ReplaceLines(Array.Empty<(int, string, decimal, decimal)>());

        replace.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_draft_cannot_be_allocated_against()
    {
        var invoice = CreateIssued();
        var draft = CreateDraft();
        draft.ReplaceLines(OneLine());

        draft.Invoking(candidate => candidate.ApplyAllocation(10m)).Should().Throw<ConflictException>();
        invoice.Invoking(candidate => candidate.ApplyAllocation(10m)).Should().NotThrow();
    }

    [Fact]
    public void Posting_locks_the_invoice_for_editing()
    {
        var invoice = CreateIssued();

        invoice.Status.Should().Be(DocumentStatus.Issued);
        invoice.IsPosted.Should().BeTrue();
        invoice.Invoking(candidate => candidate.EnsureDraft()).Should().Throw<ConflictException>();
    }

    [Fact]
    public void A_partial_allocation_moves_it_to_partially_paid()
    {
        var invoice = CreateIssued();

        invoice.ApplyAllocation(600m);

        invoice.Status.Should().Be(DocumentStatus.PartiallyPaid);
        invoice.OutstandingAmount.Should().Be(900m);
    }

    [Fact]
    public void Allocating_the_full_outstanding_amount_marks_it_paid()
    {
        var invoice = CreateIssued();

        invoice.ApplyAllocation(1500m);

        invoice.Status.Should().Be(DocumentStatus.Paid);
        invoice.OutstandingAmount.Should().Be(0m);
    }

    [Fact]
    public void Over_allocation_is_refused()
    {
        var invoice = CreateIssued();
        invoice.ApplyAllocation(1000m);

        var allocate = () => invoice.ApplyAllocation(600m);

        allocate.Should().Throw<BusinessRuleException>().WithMessage("*exceed*");
        invoice.AllocatedAmount.Should().Be(1000m);
    }

    [Fact]
    public void A_zero_or_negative_allocation_is_refused()
    {
        var invoice = CreateIssued();

        invoice.Invoking(candidate => candidate.ApplyAllocation(0m)).Should().Throw<BusinessRuleException>();
        invoice.Invoking(candidate => candidate.ApplyAllocation(-5m)).Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Releasing_an_allocation_returns_the_outstanding_amount()
    {
        var invoice = CreateIssued();
        invoice.ApplyAllocation(1500m);

        invoice.ReleaseAllocation(600m);

        invoice.Status.Should().Be(DocumentStatus.PartiallyPaid);
        invoice.OutstandingAmount.Should().Be(600m);
    }

    [Fact]
    public void Releasing_more_than_was_allocated_is_refused()
    {
        var invoice = CreateIssued();
        invoice.ApplyAllocation(100m);

        var release = () => invoice.ReleaseAllocation(200m);

        release.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_draft_cannot_be_voided_because_it_has_no_journal_to_reverse()
    {
        var invoice = CreateDraft();
        invoice.ReplaceLines(OneLine());

        var voidIt = () => invoice.Void("Not needed");

        voidIt.Should().Throw<ConflictException>();
    }

    [Fact]
    public void An_invoice_with_allocations_cannot_be_voided()
    {
        var invoice = CreateIssued();
        invoice.ApplyAllocation(100m);

        var voidIt = () => invoice.Void("Raised in error");

        voidIt.Should().Throw<BusinessRuleException>().WithMessage("*allocated*");
    }

    [Fact]
    public void Voiding_requires_a_reason()
    {
        var invoice = CreateIssued();

        var voidIt = () => invoice.Void("   ");

        voidIt.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_posted_invoice_with_nothing_allocated_can_be_voided()
    {
        var invoice = CreateIssued();

        invoice.Void("Raised against the wrong customer");

        invoice.Status.Should().Be(DocumentStatus.Voided);
        invoice.VoidReason.Should().Be("Raised against the wrong customer");
    }

    [Theory]
    [InlineData("2026-12-30", false)]
    [InlineData("2027-01-15", true)]
    public void Overdue_is_judged_against_the_due_date(string asOf, bool expected)
    {
        var invoice = CreateIssued();

        invoice.IsOverdue(DateOnly.Parse(asOf)).Should().Be(expected);
    }

    private static CustomerInvoice CreateDraft()
    {
        return CustomerInvoice.CreateDraft(1, 1, "INV-2026-0001", InvoiceDate, DueDate, 1, "Test invoice", "PO-1");
    }

    private static CustomerInvoice CreateIssued()
    {
        var invoice = CreateDraft();
        invoice.ReplaceLines(OneLine());
        invoice.MarkPosted(journalId: 42);

        return invoice;
    }

    private static (int, string, decimal, decimal)[] OneLine()
    {
        return new[] { (4000, "Consulting", 10m, 150m) };
    }
}
