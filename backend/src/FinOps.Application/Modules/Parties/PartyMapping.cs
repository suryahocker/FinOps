using FinOps.Application.Modules.Parties.Dtos;
using FinOps.Domain.Common;
using FinOps.Domain.Payables;
using FinOps.Domain.Receivables;

namespace FinOps.Application.Modules.Parties;

/// <summary>
/// Hand-written mapping for both party masters. The contact and address blocks are identical, so
/// they are converted once here rather than in each service.
/// </summary>
internal static class PartyMapping
{
    internal static ContactDetails ToContactDetails(this PartyContactRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new ContactDetails(request.ContactName, request.Email, request.Phone);
    }

    internal static PostalAddress ToPostalAddress(this PartyContactRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        return new PostalAddress(
            request.AddressLine1,
            request.AddressLine2,
            request.City,
            request.Region,
            request.PostalCode,
            request.Country);
    }

    internal static CustomerDto ToDto(this Customer customer)
    {
        ArgumentNullException.ThrowIfNull(customer);

        return new CustomerDto(
            customer.Id,
            customer.CustomerCode,
            customer.Name,
            customer.PaymentTermDays,
            customer.IsActive,
            ToContactDto(customer.Contact, customer.Address));
    }

    internal static VendorDto ToDto(this Vendor vendor)
    {
        ArgumentNullException.ThrowIfNull(vendor);

        return new VendorDto(
            vendor.Id,
            vendor.VendorCode,
            vendor.Name,
            vendor.PaymentTermDays,
            vendor.IsActive,
            ToContactDto(vendor.Contact, vendor.Address));
    }

    private static PartyContactDto ToContactDto(ContactDetails contact, PostalAddress address)
    {
        return new PartyContactDto(
            contact.ContactName,
            contact.Email,
            contact.Phone,
            address.Line1,
            address.Line2,
            address.City,
            address.Region,
            address.PostalCode,
            address.Country);
    }
}
