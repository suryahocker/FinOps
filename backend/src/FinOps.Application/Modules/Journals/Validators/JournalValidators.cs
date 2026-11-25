using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Journals.Dtos;

namespace FinOps.Application.Modules.Journals.Validators;

public sealed class SaveJournalLineRequestValidator : AbstractValidator<SaveJournalLineRequest>
{
    public SaveJournalLineRequestValidator()
    {
        RuleFor(line => line.AccountId).GreaterThan(0);
        RuleFor(line => line.Debit).MoneyNotNegative("Debit");
        RuleFor(line => line.Credit).MoneyNotNegative("Credit");
        RuleFor(line => line.Description).OptionalText("Line description", FieldLengths.Description);

        RuleFor(line => line)
            .Must(line => IsExactlyOneSided(line.Debit, line.Credit))
            .OverridePropertyName("amount")
            .WithMessage(ValidationMessages.JournalLineOneSided);
    }

    private static bool IsExactlyOneSided(decimal debit, decimal credit)
    {
        return (debit > 0 && credit == 0) || (credit > 0 && debit == 0);
    }
}

public sealed class SaveJournalRequestValidator : AbstractValidator<SaveJournalRequest>
{
    public SaveJournalRequestValidator()
    {
        RuleFor(request => request.Description).RequiredText("Description", FieldLengths.Description);
        RuleFor(request => request.Reference).OptionalText("Reference", FieldLengths.Reference);
        RuleFor(request => request.JournalDate).NotEqual(default(DateOnly));

        RuleFor(request => request.Lines)
            .NotNull()
            .Must(lines => lines is { Count: >= 2 })
            .WithMessage(ValidationMessages.JournalNeedsTwoLines);

        RuleForEach(request => request.Lines).SetValidator(new SaveJournalLineRequestValidator());

        // BR-001 is checked here for a fast, field-level message and again in the aggregate,
        // which is the authority. The database carries the same rule as CK_Jrn_Balanced.
        RuleFor(request => request.Lines)
            .Must(BeBalanced)
            .OverridePropertyName("lines")
            .WithMessage(request => BuildUnbalancedMessage(request.Lines));
    }

    private static bool BeBalanced(IList<SaveJournalLineRequest> lines)
    {
        if (lines is null or { Count: 0 })
        {
            return false;
        }

        return lines.Sum(line => line.Debit) == lines.Sum(line => line.Credit);
    }

    private static string BuildUnbalancedMessage(IList<SaveJournalLineRequest> lines)
    {
        var debits = lines?.Sum(line => line.Debit) ?? 0m;
        var credits = lines?.Sum(line => line.Credit) ?? 0m;

        return ErrorMessages.For(ErrorMessages.JournalNotBalanced, debits, credits);
    }
}

public sealed class RejectJournalRequestValidator : AbstractValidator<RejectJournalRequest>
{
    public RejectJournalRequestValidator() => RuleFor(request => request.Reason).RequiredReason();
}

public sealed class ReverseJournalRequestValidator : AbstractValidator<ReverseJournalRequest>
{
    public ReverseJournalRequestValidator()
    {
        RuleFor(request => request.Reason).RequiredReason();
        RuleFor(request => request.ReversalDate).NotEqual(default(DateOnly));
    }
}

public sealed class JournalListQueryValidator : PagedQueryValidator<JournalListQuery>
{
    public JournalListQueryValidator()
    {
        RuleFor(query => query.Reference).OptionalText("Search", FieldLengths.Description);
        RuleFor(query => query.MinAmount).MoneyNotNegative("Minimum amount").When(q => q.MinAmount.HasValue);
        RuleFor(query => query.MaxAmount).MoneyNotNegative("Maximum amount").When(q => q.MaxAmount.HasValue);
        RuleFor(query => query)
            .Must(query => !query.FromDate.HasValue || !query.ToDate.HasValue || query.ToDate >= query.FromDate)
            .OverridePropertyName("toDate")
            .WithMessage(ValidationMessages.InvalidDateRange);
    }
}
