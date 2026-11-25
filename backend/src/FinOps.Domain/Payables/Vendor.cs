using FinOps.Domain.Common;
using FinOps.Shared;

namespace FinOps.Domain.Payables;

public sealed class Vendor : AuditableEntity, IAggregateRoot
{
    private Vendor()
    {
    }

    public Vendor(int companyId, string vendorCode, string name, int paymentTermDays)
    {
        CompanyId = companyId;
        VendorCode = Guard.AgainstNullOrWhiteSpace(vendorCode).ToUpperInvariant();
        Name = Guard.AgainstNullOrWhiteSpace(name);
        PaymentTermDays = NormalizeTermDays(paymentTermDays);
        Contact = ContactDetails.Empty;
        Address = PostalAddress.Empty;
        IsActive = true;
    }

    public int CompanyId { get; private set; }

    public string VendorCode { get; private set; } = string.Empty;

    public string Name { get; private set; } = string.Empty;

    public int PaymentTermDays { get; private set; }

    public ContactDetails Contact { get; private set; } = ContactDetails.Empty;

    public PostalAddress Address { get; private set; } = PostalAddress.Empty;

    public bool IsActive { get; private set; }

    public string DisplayName
    {
        get { return $"{VendorCode} - {Name}"; }
    }

    public void Update(string name, int paymentTermDays, ContactDetails contact, PostalAddress address)
    {
        Name = Guard.AgainstNullOrWhiteSpace(name);
        PaymentTermDays = NormalizeTermDays(paymentTermDays);
        Contact = contact ?? ContactDetails.Empty;
        Address = address ?? PostalAddress.Empty;
    }

    public void Activate()
    {
        IsActive = true;
    }

    public void Deactivate()
    {
        IsActive = false;
    }

    private static int NormalizeTermDays(int days)
    {
        return days < 0 ? 0 : days;
    }
}
