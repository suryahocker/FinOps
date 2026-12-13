using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Payments.Dtos;

namespace FinOps.Application.Modules.Payments.Validators;

public sealed class PaymentAllocationRequestValidator : AbstractValidator<PaymentAllocationRequest>
{
    public PaymentAllocationRequestValidator()
    {
        RuleFor(request => request.VendorBillId).GreaterThan(0);
        RuleFor(request => request.Amount).MoneyGreaterThanZero("Allocated amount");
    }
}

public sealed class SavePaymentRequestValidator : AbstractValidator<SavePaymentRequest>
{
    public SavePaymentRequestValidator()
    {
        RuleFor(request => request.VendorId).GreaterThan(0);
        RuleFor(request => request.BankAccountId).GreaterThan(0);
        RuleFor(request => request.PaymentDate).NotEqual(default(DateOnly));
        RuleFor(request => request.Reference).OptionalText("Reference", FieldLengths.Reference);
        RuleFor(request => request.Notes).OptionalText("Notes", FieldLengths.Description);

        RuleFor(request => request.Allocations)
            .NotNull()
            .Must(allocations => allocations is { Count: > 0 })
            .WithMessage("A payment requires at least one bill allocation.");

        RuleForEach(request => request.Allocations).SetValidator(new PaymentAllocationRequestValidator());

        RuleFor(request => request.Allocations)
            .Must(HaveDistinctBills)
            .OverridePropertyName("allocations")
            .WithMessage("The same bill cannot be allocated twice on one payment.");
    }

    private static bool HaveDistinctBills(IList<PaymentAllocationRequest> allocations)
    {
        if (allocations is null)
        {
            return false;
        }

        return allocations.Select(allocation => allocation.VendorBillId).Distinct().Count() == allocations.Count;
    }
}

public sealed class PaymentListQueryValidator : PagedQueryValidator<PaymentListQuery>
{
    public PaymentListQueryValidator()
    {
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Reference);
        RuleFor(query => query)
            .Must(query => !query.FromDate.HasValue || !query.ToDate.HasValue || query.ToDate >= query.FromDate)
            .OverridePropertyName("toDate")
            .WithMessage(ValidationMessages.InvalidDateRange);
    }
}
