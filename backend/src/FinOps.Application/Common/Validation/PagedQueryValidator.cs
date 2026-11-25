using FluentValidation;
using FinOps.Shared.Constants;
using FinOps.Shared.Contracts;
using FinOps.Shared.Messages;

namespace FinOps.Application.Common.Validation;

/// <summary>Base validator every list query inherits, so paging limits are checked once.</summary>
public abstract class PagedQueryValidator<TQuery> : AbstractValidator<TQuery>
    where TQuery : PagedQuery
{
    protected PagedQueryValidator()
    {
        RuleFor(query => query.Page).GreaterThan(0);

        RuleFor(query => query.PageSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(PagingDefaults.MaxPageSize)
            .WithMessage(ValidationMessages.For(ValidationMessages.PageSizeTooLarge, PagingDefaults.MaxPageSize));
    }
}
