using System.Globalization;

namespace FinOps.Shared.Extensions;

/// <summary>
/// Culture-invariant formatting for values that travel into audit records, document numbers and
/// API payloads, so no call site has to remember to pass a format provider.
/// </summary>
public static class ValueFormatting
{
    public static string ToEntityId(this int id)
    {
        return id.ToString(CultureInfo.InvariantCulture);
    }

    public static string ToInvariant(this int value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    public static string ToInvariant(this decimal value)
    {
        return value.ToString("0.00", CultureInfo.InvariantCulture);
    }

    public static string ToIsoDate(this DateOnly date)
    {
        return date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }

    /// <summary>Short month label used by the dashboard trend chart, e.g. "Mar".</summary>
    public static string ToMonthLabel(this DateOnly date)
    {
        return date.ToString("MMM", CultureInfo.InvariantCulture);
    }
}
