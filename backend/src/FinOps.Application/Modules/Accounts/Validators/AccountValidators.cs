using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Accounts.Dtos;

namespace FinOps.Application.Modules.Accounts.Validators;

/// <summary>
/// Account code rules are shared by create and update, so they are declared once and included.
/// </summary>
internal static class AccountRules
{
    internal static void ApplyAccountCodeRules<T>(AbstractValidator<T> validator, Func<T, string> codeSelector)
        where T : class
    {
        validator.RuleFor(request => codeSelector(request))
            .RequiredText("Account code", FieldLengths.AccountCode)
            .Matches("^[0-9]{4}$").WithMessage(ValidationMessages.AccountCodeNumeric)
            .OverridePropertyName("accountCode");
    }
}

public sealed class CreateAccountRequestValidator : AbstractValidator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        AccountRules.ApplyAccountCodeRules(this, request => request.AccountCode);
        RuleFor(request => request.Name).RequiredText("Account name", FieldLengths.Name);
        RuleFor(request => request.AccountType).IsInEnum();
        RuleFor(request => request.Description).OptionalText("Description", FieldLengths.Description);
        RuleFor(request => request)
            .Must(request => AccountCodeRanges.Matches(request.AccountType, request.AccountCode))
            .OverridePropertyName("accountCode")
            .WithMessage(request => BuildRangeMessage(request.AccountType));
    }

    private static string BuildRangeMessage(AccountType accountType)
    {
        var (from, to) = AccountCodeRanges.For(accountType);
        return ValidationMessages.For(ValidationMessages.AccountCodeOutOfRange, accountType, from, to);
    }
}

public sealed class UpdateAccountRequestValidator : AbstractValidator<UpdateAccountRequest>
{
    public UpdateAccountRequestValidator()
    {
        AccountRules.ApplyAccountCodeRules(this, request => request.AccountCode);
        RuleFor(request => request.Name).RequiredText("Account name", FieldLengths.Name);
        RuleFor(request => request.AccountType).IsInEnum();
        RuleFor(request => request.Description).OptionalText("Description", FieldLengths.Description);
        RuleFor(request => request)
            .Must(request => AccountCodeRanges.Matches(request.AccountType, request.AccountCode))
            .OverridePropertyName("accountCode")
            .WithMessage(request => BuildRangeMessage(request.AccountType));
    }

    private static string BuildRangeMessage(AccountType accountType)
    {
        var (from, to) = AccountCodeRanges.For(accountType);
        return ValidationMessages.For(ValidationMessages.AccountCodeOutOfRange, accountType, from, to);
    }
}

public sealed class AccountListQueryValidator : PagedQueryValidator<AccountListQuery>
{
    public AccountListQueryValidator() =>
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Name);
}
