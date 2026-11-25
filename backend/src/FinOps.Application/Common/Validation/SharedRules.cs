using FluentValidation;
using FinOps.Shared.Constants;
using FinOps.Shared.Messages;

namespace FinOps.Application.Common.Validation;

/// <summary>
/// Reusable rule fragments so that "required", "max length" and "money" are expressed once for
/// the whole application and every message comes from ValidationMessages.
/// </summary>
public static class SharedRules
{
    public static IRuleBuilderOptions<T, string> RequiredText<T>(
        this IRuleBuilder<T, string> ruleBuilder,
        string displayName,
        int maxLength) =>
        ruleBuilder
            .NotEmpty().WithMessage(ValidationMessages.For(ValidationMessages.Required, displayName))
            .MaximumLength(maxLength)
            .WithMessage(ValidationMessages.For(ValidationMessages.MaxLength, displayName, maxLength));

    public static IRuleBuilderOptions<T, string?> OptionalText<T>(
        this IRuleBuilder<T, string?> ruleBuilder,
        string displayName,
        int maxLength) =>
        ruleBuilder
            .MaximumLength(maxLength)
            .WithMessage(ValidationMessages.For(ValidationMessages.MaxLength, displayName, maxLength));

    public static IRuleBuilderOptions<T, decimal> MoneyNotNegative<T>(
        this IRuleBuilder<T, decimal> ruleBuilder,
        string displayName) =>
        ruleBuilder
            .GreaterThanOrEqualTo(0)
            .WithMessage(ValidationMessages.For(ValidationMessages.NotNegative, displayName));

    public static IRuleBuilderOptions<T, decimal?> MoneyNotNegative<T>(
        this IRuleBuilder<T, decimal?> ruleBuilder,
        string displayName) =>
        ruleBuilder
            .GreaterThanOrEqualTo(0)
            .WithMessage(ValidationMessages.For(ValidationMessages.NotNegative, displayName));

    public static IRuleBuilderOptions<T, decimal> MoneyGreaterThanZero<T>(
        this IRuleBuilder<T, decimal> ruleBuilder,
        string displayName) =>
        ruleBuilder
            .GreaterThan(0)
            .WithMessage(ValidationMessages.For(ValidationMessages.GreaterThanZero, displayName));

    public static IRuleBuilderOptions<T, string> ValidEmail<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage(ValidationMessages.For(ValidationMessages.Required, "Email"))
            .EmailAddress().WithMessage(ValidationMessages.InvalidEmail)
            .MaximumLength(FieldLengths.Email)
            .WithMessage(ValidationMessages.For(ValidationMessages.MaxLength, "Email", FieldLengths.Email));
    }

    public static IRuleBuilderOptions<T, string> StrongPassword<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage(ValidationMessages.For(ValidationMessages.Required, "Password"))
            .MinimumLength(8).WithMessage(ValidationMessages.PasswordTooWeak)
            .Matches("[A-Z]").WithMessage(ValidationMessages.PasswordTooWeak)
            .Matches("[a-z]").WithMessage(ValidationMessages.PasswordTooWeak)
            .Matches("[0-9]").WithMessage(ValidationMessages.PasswordTooWeak);
    }

    public static IRuleBuilderOptions<T, string> RequiredReason<T>(this IRuleBuilder<T, string> ruleBuilder)
    {
        return ruleBuilder
            .NotEmpty().WithMessage(ValidationMessages.For(ValidationMessages.Required, "Reason"))
            .MaximumLength(FieldLengths.Reason)
            .WithMessage(ValidationMessages.For(ValidationMessages.MaxLength, "Reason", FieldLengths.Reason));
    }
}
