using FinOps.Domain.Banking;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Banking;

public sealed class BankTransactionTests
{
    private static readonly DateOnly TransactionDate = new(2026, 12, 5);

    [Fact]
    public void A_deposit_increases_the_bank_balance()
    {
        var transaction = CreateMovement(BankTransactionType.Deposit, 500m);

        transaction.SignedAmount.Should().Be(500m);
        transaction.Status.Should().Be(PostingStatus.Posted);
        transaction.IsTransfer.Should().BeFalse();
    }

    [Fact]
    public void A_withdrawal_reduces_the_bank_balance()
    {
        var transaction = CreateMovement(BankTransactionType.Withdrawal, 500m);

        transaction.SignedAmount.Should().Be(-500m);
    }

    [Fact]
    public void A_zero_amount_is_refused()
    {
        var create = () => CreateMovement(BankTransactionType.Deposit, 0m);

        create.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void A_transfer_cannot_be_created_as_a_movement()
    {
        var create = () => CreateMovement(BankTransactionType.Transfer, 100m);

        create.Should().Throw<BusinessRuleException>().WithMessage("*CreateTransfer*");
    }

    [Fact]
    public void A_transfer_records_its_destination_and_no_ledger_counterpart()
    {
        var transfer = BankTransaction.CreateTransfer(
            1, fromBankAccountId: 1, toBankAccountId: 2, TransactionDate, 1, 1000m, "Sweep", null);

        transfer.IsTransfer.Should().BeTrue();
        transfer.CounterBankAccountId.Should().Be(2);
        transfer.CounterAccountId.Should().BeNull();
    }

    [Fact]
    public void A_transfer_to_the_same_account_is_refused()
    {
        var create = () => BankTransaction.CreateTransfer(
            1, fromBankAccountId: 1, toBankAccountId: 1, TransactionDate, 1, 100m, "Self", null);

        create.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Voiding_requires_a_reason_and_cannot_be_repeated()
    {
        var transaction = CreateMovement(BankTransactionType.Deposit, 100m);

        transaction.Invoking(candidate => candidate.Void("  ")).Should().Throw<BusinessRuleException>();

        transaction.Void("Recorded in error");
        transaction.Status.Should().Be(PostingStatus.Voided);

        transaction.Invoking(candidate => candidate.Void("Again")).Should().Throw<ConflictException>();
    }

    private static BankTransaction CreateMovement(BankTransactionType type, decimal amount)
    {
        return BankTransaction.CreateMovement(
            1, bankAccountId: 1, TransactionDate, 1, type, amount, "Test movement", null, counterAccountId: 4000);
    }
}
