using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Ledger.Dtos;
using FinOps.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Ledger;

/// <summary>
/// Read-only ledger queries (FR-GL-001). Only posted journals reach the ledger, and every
/// aggregate is computed in the database.
/// </summary>
internal sealed class GeneralLedgerService : IGeneralLedgerService
{
    private readonly IAppDbContext _dbContext;

    public GeneralLedgerService(IAppDbContext dbContext) => _dbContext = dbContext;

    public async Task<LedgerResultDto> GetAccountLedgerAsync(
        LedgerQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var account = await _dbContext.ChartOfAccounts
            .AsNoTracking()
            .Where(candidate => candidate.Id == query.AccountId)
            .Select(candidate => new
            {
                candidate.Id,
                candidate.AccountCode,
                candidate.Name,
                candidate.NormalBalance
            })
            .FirstOrDefaultAsync(cancellationToken);

        var resolvedAccount = Guard.AgainstMissingEntity(account, "Account", query.AccountId);
        var sign = resolvedAccount.NormalBalance == NormalBalance.Debit ? 1m : -1m;

        var postedLinesForAccount = PostedLines().Where(line => line.AccountId == query.AccountId);

        var openingBalance = query.FromDate.HasValue
            ? await SumSignedAsync(
                postedLinesForAccount.Where(line => line.Journal!.JournalDate < query.FromDate!.Value),
                cancellationToken)
            : 0m;

        var linesInRange = postedLinesForAccount
            .WhereIf(query.FromDate.HasValue, line => line.Journal!.JournalDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, line => line.Journal!.JournalDate <= query.ToDate!.Value);

        var totals = await linesInRange
            .GroupBy(line => 1)
            .Select(group => new
            {
                TotalDebit = group.Sum(line => line.Debit),
                TotalCredit = group.Sum(line => line.Credit)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var orderedLines = linesInRange
            .OrderBy(line => line.Journal!.JournalDate)
            .ThenBy(line => line.JournalId)
            .ThenBy(line => line.LineNumber);

        // The running balance continues across pages, so the signed total of the rows that were
        // skipped is added to the opening balance before accumulating this page.
        var skippedSigned = query.Skip == 0
            ? 0m
            : await SumSignedAsync(orderedLines.Take(query.Skip), cancellationToken);

        var pagedRows = await orderedLines
            .Select(line => new
            {
                line.JournalId,
                line.Journal!.JournalNumber,
                line.Journal!.JournalDate,
                LineDescription = line.Description,
                JournalDescription = line.Journal!.Description,
                line.Journal!.Reference,
                line.Debit,
                line.Credit
            })
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        var runningBalance = (openingBalance + skippedSigned) * sign;
        var rows = new List<LedgerRowDto>(pagedRows.Items.Count);

        foreach (var row in pagedRows.Items)
        {
            runningBalance += (row.Debit - row.Credit) * sign;
            rows.Add(new LedgerRowDto(
                row.JournalId,
                row.JournalNumber,
                row.JournalDate,
                string.IsNullOrWhiteSpace(row.LineDescription) ? row.JournalDescription : row.LineDescription!,
                row.Reference,
                row.Debit,
                row.Credit,
                runningBalance));
        }

        var totalDebit = totals?.TotalDebit ?? 0m;
        var totalCredit = totals?.TotalCredit ?? 0m;

        return new LedgerResultDto(
            resolvedAccount.Id,
            resolvedAccount.AccountCode,
            resolvedAccount.Name,
            resolvedAccount.NormalBalance,
            query.FromDate,
            query.ToDate,
            openingBalance * sign,
            totalDebit,
            totalCredit,
            (openingBalance + totalDebit - totalCredit) * sign,
            new PagedResult<LedgerRowDto>(rows, pagedRows.Page, pagedRows.PageSize, pagedRows.TotalCount));
    }

    public async Task<PagedResult<LedgerTransactionDto>> ListTransactionsAsync(
        LedgerTransactionQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var lines = _dbContext.JournalLines
            .AsNoTracking()
            .Where(line => line.Journal != null)
            .WhereIf(query.Status.HasValue, line => line.Journal!.Status == query.Status!.Value)
            .WhereIf(!query.Status.HasValue, line => line.Journal!.Status == JournalStatus.Posted)
            .WhereIf(query.AccountId.HasValue, line => line.AccountId == query.AccountId!.Value)
            .WhereIf(query.FromDate.HasValue, line => line.Journal!.JournalDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, line => line.Journal!.JournalDate <= query.ToDate!.Value);

        return await lines
            .OrderByDescending(line => line.Journal!.JournalDate)
            .ThenByDescending(line => line.JournalId)
            .ThenBy(line => line.LineNumber)
            .Select(line => new LedgerTransactionDto(
                line.JournalId,
                line.Journal!.JournalNumber,
                line.Journal!.JournalDate,
                string.IsNullOrWhiteSpace(line.Description) ? line.Journal!.Description : line.Description!,
                line.AccountId,
                line.Account!.AccountCode,
                line.Account!.Name,
                line.Debit - line.Credit,
                line.Journal!.Status))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    private IQueryable<JournalLine> PostedLines()
    {
        return _dbContext.JournalLines
            .AsNoTracking()
            .Where(line => line.Journal != null && line.Journal.Status == JournalStatus.Posted);
    }

    private static async Task<decimal> SumSignedAsync(
        IQueryable<JournalLine> lines,
        CancellationToken cancellationToken)
    {
        return await lines.SumAsync(line => (decimal?)(line.Debit - line.Credit), cancellationToken) ?? 0m;
    }
}
