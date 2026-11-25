using FinOps.Domain.Common;
using FinOps.Shared;
using FinOps.Shared.Enums;

namespace FinOps.Domain.Organization;

/// <summary>
/// A fiscal year and its twelve monthly periods. Periods are generated with the year so the
/// product never needs a period-maintenance screen (decision Q-03).
/// </summary>
public sealed class FiscalYear : AuditableEntity, IAggregateRoot
{
    private readonly List<FiscalPeriod> _periods = new();

    private FiscalYear()
    {
    }

    private FiscalYear(int companyId, int year, DateOnly startDate, DateOnly endDate)
    {
        CompanyId = companyId;
        Year = year;
        StartDate = startDate;
        EndDate = endDate;
    }

    public int CompanyId { get; private set; }

    public int Year { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public IReadOnlyCollection<FiscalPeriod> Periods
    {
        get { return _periods.AsReadOnly(); }
    }

    /// <summary>Creates the year and its twelve periods in one step.</summary>
    public static FiscalYear CreateWithMonthlyPeriods(int companyId, int year, int startMonth)
    {
        Guard.AgainstBrokenRule(year is < 1900 or > 2200, "The fiscal year must be a realistic calendar year.");

        var normalizedStartMonth = startMonth is >= 1 and <= 12 ? startMonth : 1;
        var firstDay = new DateOnly(year, normalizedStartMonth, 1);
        var lastDay = firstDay.AddMonths(12).AddDays(-1);
        var fiscalYear = new FiscalYear(companyId, year, firstDay, lastDay);

        foreach (var offset in Enumerable.Range(0, 12))
        {
            var periodStart = firstDay.AddMonths(offset);
            var periodEnd = periodStart.AddMonths(1).AddDays(-1);
            fiscalYear._periods.Add(new FiscalPeriod(offset + 1, periodStart, periodEnd));
        }

        return fiscalYear;
    }

    public FiscalPeriod? FindPeriodContaining(DateOnly date)
    {
        return _periods.FirstOrDefault(period => period.Contains(date));
    }

    public bool HasOpenPeriods
    {
        get { return _periods.Any(period => period.Status == FiscalPeriodStatus.Open); }
    }
}
