using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Receipts.Dtos;

namespace FinOps.Application.Modules.Receipts.Validators;

public sealed class ReceiptAllocationRequestValidator : AbstractValidator<ReceiptAllocationRequest>
{
    public ReceiptAllocationRequestValidator()
    {
        RuleFor(request => request.CustomerInvoiceId).GreaterThan(0);
        RuleFor(request => request.Amount).MoneyGreaterThanZero("Allocated amount");
    }
}

public sealed class RecordReceiptRequestValidator : AbstractValidator<RecordReceiptRequest>
{
    public RecordReceiptRequestValidator()
    {
        RuleFor(request => request.CustomerId).GreaterThan(0);
        RuleFor(request => request.BankAccountId).GreaterThan(0);
        RuleFor(request => request.ReceiptDate).NotEqual(default(DateOnly));
        RuleFor(request => request.Amount).MoneyGreaterThanZero("Receipt amount");
        RuleFor(request => request.Reference).OptionalText("Reference", FieldLengths.Reference);
        RuleFor(request => request.Notes).OptionalText("Notes", FieldLengths.Description);

        RuleForEach(request => request.Allocations).SetValidator(new ReceiptAllocationRequestValidator());

        // A fast client-side check; the aggregate and the database apply the same limit.
        RuleFor(request => request)
            .Must(request => request.Allocations.Sum(allocation => allocation.Amount) <= request.Amount)
            .OverridePropertyName("allocations")
            .WithMessage("The allocations add up to more than the receipt amount.");
    }
}

public sealed class ReceiptListQueryValidator : PagedQueryValidator<ReceiptListQuery>
{
    public ReceiptListQueryValidator()
    {
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Reference);
        RuleFor(query => query)
            .Must(query => !query.FromDate.HasValue || !query.ToDate.HasValue || query.ToDate >= query.FromDate)
            .OverridePropertyName("toDate")
            .WithMessage(ValidationMessages.InvalidDateRange);
    }
}
