using FinOps.Domain.Organization;
using FluentAssertions;
using Xunit;

namespace FinOps.Domain.Tests.Organization;

public sealed class FiscalYearTests
{
    private static readonly DateTimeOffset Now = new(2026, 3, 15, 9, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Creating_a_year_generates_twelve_contiguous_periods()
    {
        var year = FiscalYear.CreateWithMonthlyPeriods(1, 2026, startMonth: 1);

        year.Periods.Should().HaveCount(12);
        year.StartDate.Should().Be(new DateOnly(2026, 1, 1));
        year.EndDate.Should().Be(new DateOnly(2026, 12, 31));
        year.Periods.All(period => period.IsOpen).Should().BeTrue();

        var ordered = year.Periods.OrderBy(period => period.PeriodNumber).ToList();
        for (var index = 1; index < ordered.Count; index++)
        {
            ordered[index].StartDate.Should().Be(ordered[index - 1].EndDate.AddDays(1));
        }
    }

    [Fact]
    public void A_date_resolves_to_the_period_that_contains_it()
    {
        var year = FiscalYear.CreateWithMonthlyPeriods(1, 2026, startMonth: 1);

        var period = year.FindPeriodContaining(new DateOnly(2026, 3, 15));

        period.Should().NotBeNull();
        period!.PeriodNumber.Should().Be(3);
    }

    [Fact]
    public void Closing_a_period_records_who_closed_it_and_blocks_posting()
    {
        var period = FiscalYear.CreateWithMonthlyPeriods(1, 2026, 1).Periods.First();

        period.Close("user-controller", Now);

        period.Status.Should().Be(FiscalPeriodStatus.Closed);
        period.ClosedBy.Should().Be("user-controller");
        period.Invoking(candidate => candidate.EnsureOpenForPosting())
            .Should().Throw<BusinessRuleException>();
    }

    [Fact]
    public void Closing_an_already_closed_period_is_refused()
    {
        var period = FiscalYear.CreateWithMonthlyPeriods(1, 2026, 1).Periods.First();
        period.Close("user-controller", Now);

        var close = () => period.Close("user-controller", Now);

        close.Should().Throw<ConflictException>();
    }

    [Fact]
    public void Reopening_clears_the_closure_stamp()
    {
        var period = FiscalYear.CreateWithMonthlyPeriods(1, 2026, 1).Periods.First();
        period.Close("user-controller", Now);

        period.Reopen();

        period.IsOpen.Should().BeTrue();
        period.ClosedBy.Should().BeNull();
        period.ClosedAtUtc.Should().BeNull();
    }
}
