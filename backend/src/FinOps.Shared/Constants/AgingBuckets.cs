namespace FinOps.Shared.Constants;

/// <summary>
/// The aging buckets defined by BR-008, declared once so the receivables and payables reports
/// cannot drift apart.
/// </summary>
public static class AgingBuckets
{
    public const string Current = "Current";
    public const string Days0To30 = "0-30";
    public const string Days31To60 = "31-60";
    public const string Days61To90 = "61-90";
    public const string Over90 = "90+";

    public static readonly IReadOnlyList<string> All = new[]
    {
        Current,
        Days0To30,
        Days31To60,
        Days61To90,
        Over90
    };

    /// <summary>Places a document in its bucket from how many days past due it is.</summary>
    public static string ForDaysPastDue(int daysPastDue)
    {
        if (daysPastDue <= 0)
        {
            return Current;
        }

        if (daysPastDue <= 30)
        {
            return Days0To30;
        }

        if (daysPastDue <= 60)
        {
            return Days31To60;
        }

        return daysPastDue <= 90 ? Days61To90 : Over90;
    }
}
