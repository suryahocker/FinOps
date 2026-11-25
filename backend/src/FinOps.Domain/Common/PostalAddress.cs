namespace FinOps.Domain.Common;

/// <summary>
/// Address value object owned by the company and by both party masters, so address columns are
/// declared once rather than repeated per table.
/// </summary>
public sealed class PostalAddress
{
    private PostalAddress()
    {
    }

    public PostalAddress(
        string? line1,
        string? line2,
        string? city,
        string? region,
        string? postalCode,
        string? country)
    {
        Line1 = line1?.Trim();
        Line2 = line2?.Trim();
        City = city?.Trim();
        Region = region?.Trim();
        PostalCode = postalCode?.Trim();
        Country = country?.Trim();
    }

    public string? Line1 { get; private set; }

    public string? Line2 { get; private set; }

    public string? City { get; private set; }

    public string? Region { get; private set; }

    public string? PostalCode { get; private set; }

    public string? Country { get; private set; }

    public static PostalAddress Empty { get; } = new();

    public bool HasValue
    {
        get
        {
            return !string.IsNullOrWhiteSpace(Line1) ||
                !string.IsNullOrWhiteSpace(City) ||
                !string.IsNullOrWhiteSpace(Country);
        }
    }

    public string SingleLine
    {
        get
        {
            return string.Join(", ", new[] { Line1, Line2, City, Region, PostalCode, Country }
                .Where(part => !string.IsNullOrWhiteSpace(part)));
        }
    }
}
