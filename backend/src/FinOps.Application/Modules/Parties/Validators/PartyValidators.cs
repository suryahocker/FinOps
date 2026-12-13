using FluentValidation;
using FinOps.Application.Common.Validation;
using FinOps.Application.Modules.Parties.Dtos;

namespace FinOps.Application.Modules.Parties.Validators;

public sealed class PartyContactRequestValidator : AbstractValidator<PartyContactRequest>
{
    public PartyContactRequestValidator()
    {
        RuleFor(request => request.ContactName).OptionalText("Contact name", FieldLengths.Name);
        RuleFor(request => request.Email).OptionalText("Email", FieldLengths.Email);
        RuleFor(request => request.Phone).OptionalText("Phone", FieldLengths.Phone);
        RuleFor(request => request.AddressLine1).OptionalText("Address line 1", FieldLengths.AddressLine);
        RuleFor(request => request.AddressLine2).OptionalText("Address line 2", FieldLengths.AddressLine);
        RuleFor(request => request.City).OptionalText("City", FieldLengths.City);
        RuleFor(request => request.Region).OptionalText("Region", FieldLengths.Region);
        RuleFor(request => request.PostalCode).OptionalText("Postal code", FieldLengths.PostalCode);
        RuleFor(request => request.Country).OptionalText("Country", FieldLengths.Country);
    }
}

public sealed class SaveCustomerRequestValidator : AbstractValidator<SaveCustomerRequest>
{
    public SaveCustomerRequestValidator()
    {
        RuleFor(request => request.CustomerCode).RequiredText("Customer code", FieldLengths.AccountCode);
        RuleFor(request => request.Name).RequiredText("Customer name", FieldLengths.Name);
        RuleFor(request => request.PaymentTermDays).InclusiveBetween(0, 365);
        RuleFor(request => request.Contact).NotNull().SetValidator(new PartyContactRequestValidator());
    }
}

public sealed class SaveVendorRequestValidator : AbstractValidator<SaveVendorRequest>
{
    public SaveVendorRequestValidator()
    {
        RuleFor(request => request.VendorCode).RequiredText("Vendor code", FieldLengths.AccountCode);
        RuleFor(request => request.Name).RequiredText("Vendor name", FieldLengths.Name);
        RuleFor(request => request.PaymentTermDays).InclusiveBetween(0, 365);
        RuleFor(request => request.Contact).NotNull().SetValidator(new PartyContactRequestValidator());
    }
}

public sealed class PartyListQueryValidator : PagedQueryValidator<PartyListQuery>
{
    public PartyListQueryValidator()
    {
        RuleFor(query => query.Search).OptionalText("Search", FieldLengths.Name);
    }
}
