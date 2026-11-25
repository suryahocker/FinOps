using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Dashboard.Dtos;
using FinOps.Application.Modules.Journals;
using FinOps.Application.Modules.Ledger;
using FinOps.Application.Modules.Ledger.Dtos;
using FinOps.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Dashboard;

/// <summary>
/// One aggregate endpoint behind the dashboard (FR-DASH-001), so the client makes a single call.
/// Every figure is derived from posted ledger activity; nothing is seeded or hard-coded.
/// </summary>
internal sealed class DashboardService : IDashboardService
{
    private const int MonthlyTrendMonths = 10;
    private const int RecentTransactionCount = 8;
    private const int ExpenseCategoryCount = 5;

    private readonly IAppDbContext _dbContext;
    private readonly IGeneralLedgerService _generalLedgerService;
    private readonly IJournalService _journalService;
    private readonly IFiscalPeriodResolver _periodResolver;
    private readonly IDateTimeProvider _dateTimeProvider;

    public DashboardService(
        IAppDbContext dbContext,
        IGeneralLedgerService generalLedgerService,
        IJournalService journalService,
        IFiscalPeriodResolver periodResolver,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _generalLedgerService = generalLedgerService;
        _journalService = journalService;
        _periodResolver = periodResolver;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken)
    {
        var today = _dateTimeProvider.Today;
        var currentMonthStart = new DateOnly(today.Year, today.Month, 1);
        var previousMonthStart = currentMonthStart.AddMonths(-1);

        var currentMonth = await GetMonthlyTotalsAsync(currentMonthStart, cancellationToken);
        var previousMonth = await GetMonthlyTotalsAsync(previousMonthStart, cancellationToken);

        var receivable = await GetControlAccountBalanceAsync(
            ControlAccountCodes.AccountsReceivable,
            today,
            cancellationToken);

        var payable = await GetControlAccountBalanceAsync(
            ControlAccountCodes.AccountsPayable,
            today,
            cancellationToken);

        var kpis = new List<KpiDto>
        {
            new(
                "revenue",
                "Total Revenue",
                currentMonth.Revenue,
                CalculateChangePercent(currentMonth.Revenue, previousMonth.Revenue),
                IncreaseIsFavourable: true),
            new(
                "expenses",
                "Total Expenses",
                currentMonth.Expenses,
                CalculateChangePercent(currentMonth.Expenses, previousMonth.Expenses),
                IncreaseIsFavourable: false),
            new("receivable", "Accounts Receivable", receivable, null, IncreaseIsFavourable: true),
            new("payable", "Accounts Payable", payable, null, IncreaseIsFavourable: false)
        };

        var period = await _periodResolver.GetCurrentPeriodAsync(cancellationToken);
        var currencyCode = await _dbContext.Companies
            .AsNoTracking()
            .Select(company => company.BaseCurrencyCode)
            .FirstOrDefaultAsync(cancellationToken) ?? "USD";

        var recentTransactions = await _generalLedgerService.ListTransactionsAsync(
            new LedgerTransactionQuery { Page = 1, PageSize = RecentTransactionCount },
            cancellationToken);

        return new DashboardSummaryDto(
            period?.Label ?? today.ToIsoDate(),
            currencyCode,
            kpis,
            await GetMonthlyTrendAsync(currentMonthStart, cancellationToken),
            await GetExpenseBreakdownAsync(currentMonthStart, cancellationToken),
            recentTransactions.Items,
            await _journalService.ListPendingApprovalsAsync(cancellationToken));
    }

    private async Task<(decimal Revenue, decimal Expenses)> GetMonthlyTotalsAsync(
        DateOnly monthStart,
        CancellationToken cancellationToken)
    {
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var totals = await PostedLinesInRange(monthStart, monthEnd)
            .GroupBy(line => line.Account!.AccountType)
            .Select(group => new
            {
                AccountType = group.Key,
                Net = group.Sum(line => line.Debit) - group.Sum(line => line.Credit)
            })
            .ToListAsync(cancellationToken);

        var revenue = -totals
            .Where(total => total.AccountType == AccountType.Revenue)
            .Sum(total => total.Net);

        var expenses = totals
            .Where(total => total.AccountType == AccountType.Expense)
            .Sum(total => total.Net);

        return (revenue, expenses);
    }

    private async Task<IReadOnlyList<MonthlyMovementDto>> GetMonthlyTrendAsync(
        DateOnly currentMonthStart,
        CancellationToken cancellationToken)
    {
        var trendStart = currentMonthStart.AddMonths(-(MonthlyTrendMonths - 1));
        var trendEnd = currentMonthStart.AddMonths(1).AddDays(-1);

        var grouped = await PostedLinesInRange(trendStart, trendEnd)
            .Where(line => line.Account!.AccountType == AccountType.Revenue
                || line.Account!.AccountType == AccountType.Expense)
            .GroupBy(line => new
            {
                line.Journal!.JournalDate.Year,
                line.Journal!.JournalDate.Month,
                line.Account!.AccountType
            })
            .Select(group => new
            {
                group.Key.Year,
                group.Key.Month,
                group.Key.AccountType,
                Net = group.Sum(line => line.Debit) - group.Sum(line => line.Credit)
            })
            .ToListAsync(cancellationToken);

        var months = Enumerable.Range(0, MonthlyTrendMonths)
            .Select(offset => trendStart.AddMonths(offset))
            .ToList();

        return months
            .Select(month =>
            {
                var revenue = -grouped
                    .Where(row => row.Year == month.Year
                        && row.Month == month.Month
                        && row.AccountType == AccountType.Revenue)
                    .Sum(row => row.Net);

                var expenses = grouped
                    .Where(row => row.Year == month.Year
                        && row.Month == month.Month
                        && row.AccountType == AccountType.Expense)
                    .Sum(row => row.Net);

                return new MonthlyMovementDto(month.ToMonthLabel(), revenue, expenses);
            })
            .ToList();
    }

    private async Task<IReadOnlyList<ExpenseCategoryDto>> GetExpenseBreakdownAsync(
        DateOnly monthStart,
        CancellationToken cancellationToken)
    {
        var monthEnd = monthStart.AddMonths(1).AddDays(-1);

        var byAccount = await PostedLinesInRange(monthStart, monthEnd)
            .Where(line => line.Account!.AccountType == AccountType.Expense)
            .GroupBy(line => new { line.Account!.AccountCode, line.Account!.Name })
            .Select(group => new ExpenseCategoryDto(
                group.Key.AccountCode,
                group.Key.Name,
                group.Sum(line => line.Debit) - group.Sum(line => line.Credit)))
            .ToListAsync(cancellationToken);

        var ranked = byAccount
            .Where(category => category.Amount > 0)
            .OrderByDescending(category => category.Amount)
            .ToList();

        if (ranked.Count <= ExpenseCategoryCount)
        {
            return ranked;
        }

        var top = ranked.Take(ExpenseCategoryCount - 1).ToList();
        var remainder = ranked.Skip(ExpenseCategoryCount - 1).Sum(category => category.Amount);
        top.Add(new ExpenseCategoryDto("other", "Other expenses", remainder));

        return top;
    }

    private async Task<decimal> GetControlAccountBalanceAsync(
        string accountCode,
        DateOnly asOfDate,
        CancellationToken cancellationToken)
    {
        var balance = await PostedLines()
            .Where(line => line.Account!.AccountCode == accountCode && line.Journal!.JournalDate <= asOfDate)
            .SumAsync(line => (decimal?)(line.Debit - line.Credit), cancellationToken);

        var net = balance ?? 0m;

        // A payable is credit-normal, so its natural positive balance is the credit side.
        return accountCode == ControlAccountCodes.AccountsPayable ? -net : net;
    }

    private static decimal? CalculateChangePercent(decimal current, decimal previous)
    {
        if (previous == 0)
        {
            return null;
        }

        var change = (current - previous) / Math.Abs(previous) * 100m;
        return Math.Round(change, 1, MidpointRounding.AwayFromZero);
    }

    private IQueryable<JournalLine> PostedLines()
    {
        return _dbContext.JournalLines
            .AsNoTracking()
            .Where(line => line.Journal != null && line.Journal.Status == JournalStatus.Posted);
    }

    private IQueryable<JournalLine> PostedLinesInRange(DateOnly fromDate, DateOnly toDate)
    {
        return PostedLines().Where(line => line.Journal!.JournalDate >= fromDate
            && line.Journal!.JournalDate <= toDate);
    }
}
