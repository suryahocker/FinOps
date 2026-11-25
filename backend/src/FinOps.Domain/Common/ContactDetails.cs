namespace FinOps.Domain.Common;

/// <summary>Contact value object owned by both party masters.</summary>
public sealed class ContactDetails
{
    private ContactDetails()
    {
    }

    public ContactDetails(string? contactName, string? email, string? phone)
    {
        ContactName = contactName?.Trim();
        Email = email?.Trim();
        Phone = phone?.Trim();
    }

    public string? ContactName { get; private set; }

    public string? Email { get; private set; }

    public string? Phone { get; private set; }

    public static ContactDetails Empty { get; } = new();
}
