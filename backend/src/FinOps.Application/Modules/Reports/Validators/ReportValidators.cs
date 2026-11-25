using FluentValidation;
using FinOps.Application.Modules.Reports.Dtos;

namespace FinOps.Application.Modules.Reports.Validators;

public sealed class ProfitAndLossQueryValidator : AbstractValidator<ProfitAndLossQuery>
{
    public ProfitAndLossQueryValidator()
    {
        RuleFor(query => query.FromDate).NotEqual(default(DateOnly));
        RuleFor(query => query.ToDate)
            .NotEqual(default(DateOnly))
            .GreaterThanOrEqualTo(query => query.FromDate)
            .WithMessage(ValidationMessages.InvalidDateRange);
    }
}
