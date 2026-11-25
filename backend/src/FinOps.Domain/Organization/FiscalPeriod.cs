using FinOps.Domain.Common;
using FinOps.Shared;
using FinOps.Shared.Enums;
using FinOps.Shared.Messages;

namespace FinOps.Domain.Organization;

/// <summary>One accounting period. A closed period blocks posting (BR-005).</summary>
public sealed class FiscalPeriod : AuditableEntity
{
    private FiscalPeriod()
    {
    }

    internal FiscalPeriod(int periodNumber, DateOnly startDate, DateOnly endDate)
    {
        Guard.AgainstBrokenRule(periodNumber is < 1 or > 12, "The period number must be between 1 and 12.");
        Guard.AgainstBrokenRule(endDate < startDate, ValidationMessages.InvalidDateRange);

        PeriodNumber = periodNumber;
        StartDate = startDate;
        EndDate = endDate;
        Status = FiscalPeriodStatus.Open;
    }

    public int FiscalYearId { get; private set; }

    public FiscalYear? FiscalYear { get; private set; }

    public int PeriodNumber { get; private set; }

    public DateOnly StartDate { get; private set; }

    public DateOnly EndDate { get; private set; }

    public FiscalPeriodStatus Status { get; private set; }

    public string? ClosedBy { get; private set; }

    public DateTimeOffset? ClosedAtUtc { get; private set; }

    public bool IsOpen
    {
        get { return Status == FiscalPeriodStatus.Open; }
    }

    public string Label
    {
        get { return $"{StartDate:yyyy} / {PeriodNumber:00}"; }
    }

    public bool Contains(DateOnly date)
    {
        return date >= StartDate && date <= EndDate;
    }

    public void Close(string userId, DateTimeOffset whenUtc)
    {
        Guard.AgainstNullOrWhiteSpace(userId);
        Guard.AgainstConflict(
            Status == FiscalPeriodStatus.Closed,
            ErrorMessages.For(ErrorMessages.FiscalPeriodAlreadyClosed, Label));

        Status = FiscalPeriodStatus.Closed;
        ClosedBy = userId;
        ClosedAtUtc = whenUtc;
    }

    public void Reopen()
    {
        Guard.AgainstConflict(
            Status == FiscalPeriodStatus.Open,
            ErrorMessages.For(ErrorMessages.FiscalPeriodAlreadyOpen, Label));

        Status = FiscalPeriodStatus.Open;
        ClosedBy = null;
        ClosedAtUtc = null;
    }

    /// <summary>Guard used by every posting path (BR-005).</summary>
    public void EnsureOpenForPosting()
    {
        Guard.AgainstBrokenRule(
            Status == FiscalPeriodStatus.Closed,
            ErrorMessages.For(ErrorMessages.PeriodClosed, Label));
    }
}
