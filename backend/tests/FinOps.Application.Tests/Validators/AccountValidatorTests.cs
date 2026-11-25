using FinOps.Application.Modules.Accounts.Dtos;
using FinOps.Application.Modules.Accounts.Validators;
using FluentAssertions;
using Xunit;

namespace FinOps.Application.Tests.Validators;

public sealed class AccountValidatorTests
{
    private readonly CreateAccountRequestValidator _validator = new();

    [Theory]
    [InlineData("1200", AccountType.Asset)]
    [InlineData("2000", AccountType.Liability)]
    [InlineData("6120", AccountType.Expense)]
    public void A_code_inside_its_type_range_passes(string accountCode, AccountType accountType)
    {
        var result = _validator.Validate(BuildRequest(accountCode, accountType));

        result.IsValid.Should().BeTrue();
    }

    [Theory]
    [InlineData("4000", AccountType.Asset)]
    [InlineData("1200", AccountType.Revenue)]
    public void A_code_outside_its_type_range_fails(string accountCode, AccountType accountType)
    {
        var result = _validator.Validate(BuildRequest(accountCode, accountType));

        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(failure => failure.PropertyName == "accountCode");
    }

    [Theory]
    [InlineData("12")]
    [InlineData("12A4")]
    [InlineData("12000")]
    public void A_code_that_is_not_four_digits_fails(string accountCode)
    {
        var result = _validator.Validate(BuildRequest(accountCode, AccountType.Asset));

        result.IsValid.Should().BeFalse();
    }

    private static CreateAccountRequest BuildRequest(string accountCode, AccountType accountType)
    {
        return new CreateAccountRequest { AccountCode = accountCode, Name = "Test account", AccountType = accountType };
    }
}
