using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Documents.Validators;
using FinOps.Application.Modules.Invoices.Dtos;

namespace FinOps.Application.Modules.Invoices.Validators;

public sealed class SaveInvoiceRequestValidator : AbstractValidator<SaveInvoiceRequest>
{
    public SaveInvoiceRequestValidator()
    {
        RuleFor(request => request.CustomerId).GreaterThan(0);
        RuleFor(request => request.Description).RequiredText("Description", FieldLengths.Description);
        RuleFor(request => request.Reference).OptionalText("Reference", FieldLengths.Reference);
        RuleFor(request => request.DocumentDate).NotEqual(default(DateOnly));

        RuleFor(request => request.DueDate)
            .NotEqual(default(DateOnly))
            .GreaterThanOrEqualTo(request => request.DocumentDate)
            .WithMessage(ValidationMessages.DueDateBeforeInvoiceDate);

        RuleFor(request => request.Lines)
            .NotNull()
            .Must(lines => lines is { Count: > 0 })
            .WithMessage("An invoice requires at least one line.");

        RuleForEach(request => request.Lines).SetValidator(new SaveDocumentLineRequestValidator());
    }
}

public sealed class InvoiceListQueryValidator : PagedQueryValidator<InvoiceListQuery>
{
    public InvoiceListQueryValidator()
    {
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Description);
        RuleFor(query => query)
            .Must(query => !query.FromDate.HasValue || !query.ToDate.HasValue || query.ToDate >= query.FromDate)
            .OverridePropertyName("toDate")
            .WithMessage(ValidationMessages.InvalidDateRange);
    }
}
