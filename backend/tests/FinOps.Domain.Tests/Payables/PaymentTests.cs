using FinOps.Domain.Accounting;
using FinOps.Domain.Common;
using FinOps.Domain.Organization;
using FinOps.Domain.Payables;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Payables;

/// <summary>
/// Maker-checker on outgoing money (BR-003 applied to payments), and the settlement of the bills
/// a payment covers.
/// </summary>
public sealed class PaymentTests
{
    private const string Preparer = "user-preparer";
    private const string Approver = "user-approver";

    private static readonly DateOnly PaymentDate = new(2026, 12, 5);
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);

    // An in-memory aggregate has Id 0 because it was never persisted. Post verifies that the
    // period it is handed is the payment's own, so the payment is created against that same id.
    private const int PeriodId = 0;

    [Fact]
    public void The_payment_total_is_the_sum_of_its_allocations()
    {
        var payment = CreateDraft();
        var first = CreateReceivedBill(500m, "BILL-1", billId: 1);
        var second = CreateReceivedBill(300m, "BILL-2", billId: 2);

        payment.ReplaceAllocations(new[] { (first, 500m), (second, 200m) });

        payment.Amount.Should().Be(700m);
        payment.Allocations.Should().HaveCount(2);
    }

    [Fact]
    public void Allocating_more_than_a_bill_owes_is_refused()
    {
        var payment = CreateDraft();
        var bill = CreateReceivedBill(500m, "BILL-1");

        var allocate = () => payment.ReplaceAllocations(new[] { (bill, 600m) });

        allocate.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_bill_belonging_to_another_vendor_is_refused()
    {
        var payment = CreateDraft();
        var otherVendorsBill = VendorBill.CreateDraft(
            1, vendorId: 99, "BILL-9", PaymentDate, PaymentDate.AddDays(15), 1, "Other", null);

        otherVendorsBill.ReplaceLines(new[] { (6120, "Line", 1m, 100m) });
        otherVendorsBill.MarkPosted(7);

        var allocate = () => payment.ReplaceAllocations(new[] { (otherVendorsBill, 100m) });

        allocate.Should().Throw<BusinessRuleException>().WithMessage("*same vendor*");
    }

    [Fact]
    public void The_same_bill_cannot_be_allocated_twice()
    {
        var payment = CreateDraft();
        var bill = CreateReceivedBill(500m, "BILL-1");

        var allocate = () => payment.ReplaceAllocations(new[] { (bill, 100m), (bill, 100m) });

        allocate.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_payment_with_no_allocations_cannot_be_submitted()
    {
        var payment = CreateDraft();

        var submit = () => payment.Submit(Preparer, Now);

        submit.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void The_preparer_cannot_approve_their_own_payment()
    {
        var payment = CreateSubmitted();

        var approve = () => payment.Approve(Preparer, Now);

        approve.Should().Throw<SelfApprovalNotAllowed>();
        payment.Status.Should().Be(PaymentStatus.Submitted);
    }

    [Fact]
    public void Another_user_can_approve_a_submitted_payment()
    {
        var payment = CreateSubmitted();

        payment.Approve(Approver, Now);

        payment.Status.Should().Be(PaymentStatus.Approved);
        payment.ApprovedBy.Should().Be(Approver);
    }

    [Fact]
    public void Rejection_returns_it_to_draft_with_the_reason_kept()
    {
        var payment = CreateSubmitted();

        payment.Reject(Approver, "Wrong bank account");

        payment.Status.Should().Be(PaymentStatus.Draft);
        payment.RejectionReason.Should().Be("Wrong bank account");
        payment.SubmittedBy.Should().BeNull();
    }

    [Fact]
    public void A_submitted_payment_cannot_be_posted_without_approval()
    {
        var payment = CreateSubmitted();

        var post = () => payment.Post(Approver, Now, CreateOpenPeriod(), Array.Empty<VendorBill>());

        post.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Posting_settles_every_allocated_bill()
    {
        var bill = CreateReceivedBill(500m, "BILL-1");
        var payment = CreateApproved(bill, 500m);

        payment.Post(Approver, Now, CreateOpenPeriod(), new[] { bill });

        payment.Status.Should().Be(PaymentStatus.Posted);
        bill.Status.Should().Be(DocumentStatus.Paid);
        bill.OutstandingAmount.Should().Be(0m);
    }

    [Fact]
    public void Posting_into_a_closed_period_is_refused()
    {
        var bill = CreateReceivedBill(500m, "BILL-1");
        var payment = CreateApproved(bill, 500m);
        var period = CreateOpenPeriod();
        period.Close(Approver, Now);

        var post = () => payment.Post(Approver, Now, period, new[] { bill });

        post.Should().Throw<BusinessRuleException>().WithMessage("*closed*");
        bill.AllocatedAmount.Should().Be(0m, "a refused posting must not settle anything");
    }

    [Fact]
    public void Voiding_a_posted_payment_releases_the_bills_it_settled()
    {
        var bill = CreateReceivedBill(500m, "BILL-1");
        var payment = CreateApproved(bill, 500m);
        payment.Post(Approver, Now, CreateOpenPeriod(), new[] { bill });
        payment.MarkPosted(99);

        payment.Void("Sent to the wrong vendor", new[] { bill });

        payment.Status.Should().Be(PaymentStatus.Voided);
        bill.Status.Should().Be(DocumentStatus.Issued);
        bill.OutstandingAmount.Should().Be(500m);
    }

    [Fact]
    public void Only_a_posted_payment_can_be_voided()
    {
        var payment = CreateSubmitted();

        var voidIt = () => payment.Void("Changed my mind", Array.Empty<VendorBill>());

        voidIt.Should().Throw<ConflictException>();
    }

    private static Payment CreateDraft()
    {
        return Payment.CreateDraft(1, vendorId: 1, "PAY-2026-0001", PaymentDate, PeriodId, 1, "REF-1", null);
    }

    private static Payment CreateSubmitted()
    {
        var payment = CreateDraft();
        payment.ReplaceAllocations(new[] { (CreateReceivedBill(500m, "BILL-1"), 500m) });
        payment.SetCreated(Preparer, Now);
        payment.Submit(Preparer, Now);

        return payment;
    }

    private static Payment CreateApproved(VendorBill bill, decimal amount)
    {
        var payment = CreateDraft();
        payment.ReplaceAllocations(new[] { (bill, amount) });
        payment.SetCreated(Preparer, Now);
        payment.Submit(Preparer, Now);
        payment.Approve(Approver, Now);

        return payment;
    }

    /// <summary>
    /// Builds a received bill. The identity is assigned by reflection because EF normally
    /// supplies it, and the allocation rules key on it: two unpersisted bills would otherwise
    /// both have Id 0 and look like the same bill.
    /// </summary>
    private static VendorBill CreateReceivedBill(decimal total, string number, int billId = 1)
    {
        var bill = VendorBill.CreateDraft(
            1, vendorId: 1, number, PaymentDate, PaymentDate.AddDays(15), PeriodId, "Test bill", null);

        bill.ReplaceLines(new[] { (6120, "Line", 1m, total) });
        bill.MarkPosted(journalId: 42);
        SetIdentity(bill, billId);

        return bill;
    }

    private static void SetIdentity(object entity, int id)
    {
        typeof(BaseEntity)
            .GetProperty(nameof(BaseEntity.Id))!
            .SetValue(entity, id);
    }

    private static FiscalPeriod CreateOpenPeriod()
    {
        return FiscalYear.CreateWithMonthlyPeriods(1, 2026, 1).Periods.First(period => period.PeriodNumber == 1);
    }
}
