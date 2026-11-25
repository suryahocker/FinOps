using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Fiscal.Dtos;

namespace FinOps.Application.Modules.Fiscal.Validators;

public sealed class CreateFiscalYearRequestValidator : AbstractValidator<CreateFiscalYearRequest>
{
    public CreateFiscalYearRequestValidator() =>
        RuleFor(request => request.Year).InclusiveBetween(1900, 2200);
}

public sealed class ReopenPeriodRequestValidator : AbstractValidator<ReopenPeriodRequest>
{
    public ReopenPeriodRequestValidator() => RuleFor(request => request.Reason).RequiredReason();
}
