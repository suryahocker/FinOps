using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Fiscal;

/// <summary>
/// Resolves the accounting period for a date. Every posting path uses this, so the closed-period
/// rule (BR-005) is applied identically by journals, invoices, bills and payments.
/// </summary>
internal sealed class FiscalPeriodResolver : IFiscalPeriodResolver
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public FiscalPeriodResolver(IAppDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<FiscalPeriod> GetPeriodForDateAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var period = await _dbContext.FiscalPeriods
            .FirstOrDefaultAsync(
                candidate => candidate.StartDate <= date && candidate.EndDate >= date,
                cancellationToken);

        if (period is null)
        {
            throw new BusinessRuleException(ErrorMessages.For(ErrorMessages.NoOpenPeriodForDate, date));
        }

        return period;
    }

    public async Task<FiscalPeriod> GetOpenPeriodForDateAsync(DateOnly date, CancellationToken cancellationToken)
    {
        var period = await GetPeriodForDateAsync(date, cancellationToken);
        period.EnsureOpenForPosting();

        return period;
    }

    public Task<FiscalPeriod?> GetCurrentPeriodAsync(CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;

        return _dbContext.FiscalPeriods
            .AsNoTracking()
            .FirstOrDefaultAsync(period => period.StartDate <= today && period.EndDate >= today, cancellationToken);
    }
}
