using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Company.Dtos;
using FinOps.Shared.Constants;

namespace FinOps.Application.Modules.Company.Validators;

public sealed class UpdateCompanyRequestValidator : AbstractValidator<UpdateCompanyRequest>
{
    public UpdateCompanyRequestValidator()
    {
        RuleFor(request => request.Name).RequiredText("Company name", FieldLengths.Name);
        RuleFor(request => request.LegalName).RequiredText("Legal name", FieldLengths.LegalName);
        RuleFor(request => request.TaxId).OptionalText("Tax id", FieldLengths.TaxId);
        RuleFor(request => request.Email).OptionalText("Email", FieldLengths.Email);
        RuleFor(request => request.Phone).OptionalText("Phone", FieldLengths.Phone);
        RuleFor(request => request.FiscalYearStartMonth).InclusiveBetween(1, 12);
        RuleFor(request => request.AddressLine1).OptionalText("Address line 1", FieldLengths.AddressLine);
        RuleFor(request => request.AddressLine2).OptionalText("Address line 2", FieldLengths.AddressLine);
        RuleFor(request => request.City).OptionalText("City", FieldLengths.City);
        RuleFor(request => request.Region).OptionalText("Region", FieldLengths.Region);
        RuleFor(request => request.PostalCode).OptionalText("Postal code", FieldLengths.PostalCode);
        RuleFor(request => request.Country).OptionalText("Country", FieldLengths.Country);
    }
}
