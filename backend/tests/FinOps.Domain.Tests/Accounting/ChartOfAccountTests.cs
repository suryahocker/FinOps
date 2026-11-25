using FinOps.Domain.Accounting;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Accounting;

public sealed class ChartOfAccountTests
{
    [Theory]
    [InlineData(AccountType.Asset, "1200", NormalBalance.Debit)]
    [InlineData(AccountType.Liability, "2000", NormalBalance.Credit)]
    [InlineData(AccountType.Equity, "3000", NormalBalance.Credit)]
    [InlineData(AccountType.Revenue, "4000", NormalBalance.Credit)]
    [InlineData(AccountType.Expense, "6120", NormalBalance.Debit)]
    public void Normal_balance_is_derived_from_the_account_type(
        AccountType accountType,
        string accountCode,
        NormalBalance expected)
    {
        var account = new ChartOfAccount(1, accountCode, "Test account", accountType, null);

        account.NormalBalance.Should().Be(expected);
    }

    [Theory]
    [InlineData(AccountType.Asset, "4000")]
    [InlineData(AccountType.Revenue, "1200")]
    [InlineData(AccountType.Expense, "2000")]
    public void Account_code_outside_the_range_for_its_type_is_refused(AccountType accountType, string accountCode)
    {
        var create = () => new ChartOfAccount(1, accountCode, "Test account", accountType, null);

        create.Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void An_inactive_account_cannot_be_used_on_a_transaction()
    {
        var account = new ChartOfAccount(1, "6120", "Cloud Hosting", AccountType.Expense, null);
        account.Deactivate();

        var use = () => account.EnsureUsableOnTransaction();

        use.Should().Throw<BusinessRuleException>().WithMessage("*inactive*");
    }

    [Fact]
    public void Revenue_and_expense_accounts_are_flagged_for_profit_and_loss()
    {
        var revenue = new ChartOfAccount(1, "4000", "Service Revenue", AccountType.Revenue, null);
        var asset = new ChartOfAccount(1, "1010", "Bank", AccountType.Asset, null);

        revenue.IsProfitAndLossAccount.Should().BeTrue();
        asset.IsProfitAndLossAccount.Should().BeFalse();
    }
}
