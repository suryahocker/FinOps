using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Reports.Dtos;
using FinOps.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Reports;

/// <summary>
/// The three MVP reports (FR-RPT-001 to FR-RPT-003, scope confirmed by decision A-2). Every
/// figure is grouped and summed in the database and includes posted journals only.
/// </summary>
internal sealed class ReportService : IReportService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public ReportService(IAppDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<TrialBalanceDto> GetTrialBalanceAsync(
        TrialBalanceQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var asOfDate = query.AsOfDate ?? _dateTimeProvider.Today;

        var balances = await PostedLines()
            .Where(line => line.Journal!.JournalDate <= asOfDate)
            .GroupBy(line => new
            {
                line.AccountId,
                line.Account!.AccountCode,
                line.Account!.Name,
                line.Account!.AccountType
            })
            .Select(group => new
            {
                group.Key.AccountId,
                group.Key.AccountCode,
                group.Key.Name,
                group.Key.AccountType,
                NetAmount = group.Sum(line => line.Debit) - group.Sum(line => line.Credit)
            })
            .Where(balance => balance.NetAmount != 0)
            .OrderBy(balance => balance.AccountCode)
            .ToListAsync(cancellationToken);

        // Each account is reported on its natural side: a net debit in the debit column, a net
        // credit in the credit column. The two columns must agree, which is the integrity check.
        var rows = balances
            .Select(balance => new TrialBalanceRowDto(
                balance.AccountId,
                balance.AccountCode,
                balance.Name,
                balance.AccountType,
                balance.NetAmount > 0 ? balance.NetAmount : 0m,
                balance.NetAmount < 0 ? -balance.NetAmount : 0m))
            .ToList();

        var totalDebit = rows.Sum(row => row.Debit);
        var totalCredit = rows.Sum(row => row.Credit);

        return new TrialBalanceDto(asOfDate, rows, totalDebit, totalCredit, totalDebit == totalCredit);
    }

    public async Task<ProfitAndLossDto> GetProfitAndLossAsync(
        ProfitAndLossQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var movements = await PostedLines()
            .Where(line => line.Journal!.JournalDate >= query.FromDate
                && line.Journal!.JournalDate <= query.ToDate
                && (line.Account!.AccountType == AccountType.Revenue
                    || line.Account!.AccountType == AccountType.Expense))
            .GroupBy(line => new
            {
                line.AccountId,
                line.Account!.AccountCode,
                line.Account!.Name,
                line.Account!.AccountType
            })
            .Select(group => new
            {
                group.Key.AccountId,
                group.Key.AccountCode,
                group.Key.Name,
                group.Key.AccountType,
                NetAmount = group.Sum(line => line.Debit) - group.Sum(line => line.Credit)
            })
            .ToListAsync(cancellationToken);

        // Revenue accounts are credit-normal, so a credit movement is positive income.
        var revenue = movements
            .Where(movement => movement.AccountType == AccountType.Revenue)
            .Select(movement => new ProfitAndLossRowDto(
                movement.AccountId,
                movement.AccountCode,
                movement.Name,
                -movement.NetAmount))
            .Where(row => row.Amount != 0)
            .OrderBy(row => row.AccountCode)
            .ToList();

        var expenses = movements
            .Where(movement => movement.AccountType == AccountType.Expense)
            .Select(movement => new ProfitAndLossRowDto(
                movement.AccountId,
                movement.AccountCode,
                movement.Name,
                movement.NetAmount))
            .Where(row => row.Amount != 0)
            .OrderBy(row => row.AccountCode)
            .ToList();

        var totalRevenue = revenue.Sum(row => row.Amount);
        var totalExpenses = expenses.Sum(row => row.Amount);

        return new ProfitAndLossDto(
            query.FromDate,
            query.ToDate,
            revenue,
            expenses,
            totalRevenue,
            totalExpenses,
            totalRevenue - totalExpenses);
    }

    private IQueryable<JournalLine> PostedLines()
    {
        return _dbContext.JournalLines
            .AsNoTracking()
            .Where(line => line.Journal != null && line.Journal.Status == JournalStatus.Posted);
    }
}
