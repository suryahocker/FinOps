using FinOps.Domain.Receivables;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Receivables;

/// <summary>
/// A receipt and an invoice each apply their own limit, so neither side can be over-allocated
/// however the other behaves.
/// </summary>
public sealed class ReceiptTests
{
    private static readonly DateOnly ReceiptDate = new(2026, 12, 5);

    [Fact]
    public void A_new_receipt_is_posted_and_fully_unallocated()
    {
        var receipt = CreateReceipt(1000m);

        receipt.Status.Should().Be(PostingStatus.Posted);
        receipt.AllocatedAmount.Should().Be(0m);
        receipt.UnallocatedAmount.Should().Be(1000m);
    }

    [Fact]
    public void A_zero_amount_receipt_is_refused()
    {
        var create = () => CreateReceipt(0m);

        create.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Allocating_moves_both_the_receipt_and_the_invoice()
    {
        var receipt = CreateReceipt(1000m);
        var invoice = CreateIssuedInvoice(1500m);

        receipt.Allocate(invoice, 400m);

        receipt.AllocatedAmount.Should().Be(400m);
        receipt.UnallocatedAmount.Should().Be(600m);
        invoice.AllocatedAmount.Should().Be(400m);
        invoice.OutstandingAmount.Should().Be(1100m);
        receipt.Allocations.Should().HaveCount(1);
    }

    [Fact]
    public void Allocating_more_than_the_receipt_holds_is_refused()
    {
        var receipt = CreateReceipt(500m);
        var invoice = CreateIssuedInvoice(1500m);

        var allocate = () => receipt.Allocate(invoice, 600m);

        allocate.Should().Throw<BusinessRuleException>();
        invoice.AllocatedAmount.Should().Be(0m, "the invoice must not move when the receipt refuses");
    }

    [Fact]
    public void Allocating_more_than_the_invoice_still_owes_is_refused()
    {
        var receipt = CreateReceipt(5000m);
        var invoice = CreateIssuedInvoice(1500m);

        var allocate = () => receipt.Allocate(invoice, 2000m);

        allocate.Should().Throw<BusinessRuleException>();
        receipt.AllocatedAmount.Should().Be(0m, "the receipt must not move when the invoice refuses");
    }

    [Fact]
    public void A_receipt_cannot_be_allocated_to_another_customers_invoice()
    {
        var receipt = CreateReceipt(1000m);
        var otherCustomersInvoice = CustomerInvoice.CreateDraft(
            1, customerId: 99, "INV-2026-0009", ReceiptDate, ReceiptDate.AddDays(30), 1, "Other", null);

        otherCustomersInvoice.ReplaceLines(new[] { (4000, "Line", 1m, 500m) });
        otherCustomersInvoice.MarkPosted(7);

        var allocate = () => receipt.Allocate(otherCustomersInvoice, 100m);

        allocate.Should().Throw<BusinessRuleException>().WithMessage("*same customer*");
    }

    [Fact]
    public void The_same_invoice_cannot_be_allocated_twice_on_one_receipt()
    {
        var receipt = CreateReceipt(1000m);
        var invoice = CreateIssuedInvoice(1500m);
        receipt.Allocate(invoice, 100m);

        var allocateAgain = () => receipt.Allocate(invoice, 100m);

        allocateAgain.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Removing_an_allocation_returns_the_amount_to_both_sides()
    {
        var receipt = CreateReceipt(1000m);
        var invoice = CreateIssuedInvoice(1500m);
        var allocation = receipt.Allocate(invoice, 400m);

        receipt.RemoveAllocation(allocation, invoice);

        receipt.AllocatedAmount.Should().Be(0m);
        receipt.UnallocatedAmount.Should().Be(1000m);
        invoice.AllocatedAmount.Should().Be(0m);
        invoice.Status.Should().Be(DocumentStatus.Issued);
        receipt.Allocations.Should().BeEmpty();
    }

    [Fact]
    public void A_receipt_with_allocations_cannot_be_voided()
    {
        var receipt = CreateReceipt(1000m);
        var invoice = CreateIssuedInvoice(1500m);
        receipt.Allocate(invoice, 100m);

        var voidIt = () => receipt.Void("Returned");

        voidIt.Should().Throw<BusinessRuleException>().WithMessage("*allocated*");
    }

    [Fact]
    public void An_unallocated_receipt_can_be_voided_and_then_refuses_further_allocation()
    {
        var receipt = CreateReceipt(1000m);
        var invoice = CreateIssuedInvoice(1500m);

        receipt.Void("Cheque bounced");

        receipt.Status.Should().Be(PostingStatus.Voided);
        receipt.Invoking(candidate => candidate.Allocate(invoice, 10m)).Should().Throw<ConflictException>();
    }

    private static Receipt CreateReceipt(decimal amount)
    {
        return Receipt.Create(1, 1, "RCT-2026-0001", ReceiptDate, 1, 1, amount, "WIRE-1", null);
    }

    private static CustomerInvoice CreateIssuedInvoice(decimal total)
    {
        var invoice = CustomerInvoice.CreateDraft(
            1, customerId: 1, "INV-2026-0001", ReceiptDate, ReceiptDate.AddDays(30), 1, "Test", null);

        invoice.ReplaceLines(new[] { (4000, "Line", 1m, total) });
        invoice.MarkPosted(journalId: 42);

        return invoice;
    }
}
