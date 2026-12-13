using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Documents.Dtos;

namespace FinOps.Application.Modules.Documents.Validators;

public sealed class VoidRequestValidator : AbstractValidator<VoidRequest>
{
    public VoidRequestValidator()
    {
        RuleFor(request => request.Reason).RequiredReason();
    }
}

public sealed class RejectRequestValidator : AbstractValidator<RejectRequest>
{
    public RejectRequestValidator()
    {
        RuleFor(request => request.Reason).RequiredReason();
    }
}

public sealed class SaveDocumentLineRequestValidator : AbstractValidator<SaveDocumentLineRequest>
{
    public SaveDocumentLineRequestValidator()
    {
        RuleFor(line => line.AccountId).GreaterThan(0);
        RuleFor(line => line.Description).RequiredText("Line description", FieldLengths.Description);
        RuleFor(line => line.Quantity).MoneyGreaterThanZero("Quantity");
        RuleFor(line => line.UnitPrice).MoneyNotNegative("Unit price");
    }
}
