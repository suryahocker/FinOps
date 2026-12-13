using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Aging.Dtos;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Aging;

/// <summary>
/// Builds both aging reports from one shared routine: the two differ only in which documents and
/// which party they read, so the bucketing is written once (BR-008).
/// </summary>
internal sealed class AgingService : IAgingService
{
    private readonly IAppDbContext _dbContext;
    private readonly IDateTimeProvider _dateTimeProvider;

    public AgingService(IAppDbContext dbContext, IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<AgingReportDto> GetReceivablesAgingAsync(
        AgingQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var asOfDate = query.AsOfDate ?? _dateTimeProvider.Today;

        var outstanding = await _dbContext.CustomerInvoices
            .AsNoTracking()
            .Where(invoice => (invoice.Status == DocumentStatus.Issued
                    || invoice.Status == DocumentStatus.PartiallyPaid)
                && invoice.TotalAmount > invoice.AllocatedAmount
                && invoice.DocumentDate <= asOfDate)
            .Select(invoice => new OutstandingDocument(
                invoice.CustomerId,
                invoice.Customer!.CustomerCode,
                invoice.Customer!.Name,
                invoice.DueDate,
                invoice.TotalAmount - invoice.AllocatedAmount))
            .ToListAsync(cancellationToken);

        return BuildReport(asOfDate, outstanding);
    }

    public async Task<AgingReportDto> GetPayablesAgingAsync(
        AgingQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var asOfDate = query.AsOfDate ?? _dateTimeProvider.Today;

        var outstanding = await _dbContext.VendorBills
            .AsNoTracking()
            .Where(bill => (bill.Status == DocumentStatus.Issued || bill.Status == DocumentStatus.PartiallyPaid)
                && bill.TotalAmount > bill.AllocatedAmount
                && bill.DocumentDate <= asOfDate)
            .Select(bill => new OutstandingDocument(
                bill.VendorId,
                bill.Vendor!.VendorCode,
                bill.Vendor!.Name,
                bill.DueDate,
                bill.TotalAmount - bill.AllocatedAmount))
            .ToListAsync(cancellationToken);

        return BuildReport(asOfDate, outstanding);
    }

    /// <summary>
    /// Buckets the outstanding documents by party. The grouping happens in memory because the
    /// query has already reduced the data to one small row per open document.
    /// </summary>
    private static AgingReportDto BuildReport(DateOnly asOfDate, List<OutstandingDocument> documents)
    {
        var rows = documents
            .GroupBy(document => new { document.PartyId, document.PartyCode, document.PartyName })
            .Select(group => BuildRow(
                group.Key.PartyId,
                group.Key.PartyCode,
                group.Key.PartyName,
                group,
                asOfDate))
            .OrderBy(row => row.PartyCode)
            .ToList();

        var totals = new AgingRowDto(
            0,
            string.Empty,
            "Total",
            rows.Sum(row => row.Current),
            rows.Sum(row => row.Days0To30),
            rows.Sum(row => row.Days31To60),
            rows.Sum(row => row.Days61To90),
            rows.Sum(row => row.Over90),
            rows.Sum(row => row.Total));

        return new AgingReportDto(asOfDate, rows, totals);
    }

    private static AgingRowDto BuildRow(
        int partyId,
        string partyCode,
        string partyName,
        IEnumerable<OutstandingDocument> documents,
        DateOnly asOfDate)
    {
        var byBucket = documents
            .GroupBy(document => AgingBuckets.ForDaysPastDue(asOfDate.DayNumber - document.DueDate.DayNumber))
            .ToDictionary(group => group.Key, group => group.Sum(document => document.Outstanding), StringComparer.Ordinal);

        decimal AmountIn(string bucket)
        {
            return byBucket.TryGetValue(bucket, out var amount) ? amount : 0m;
        }

        return new AgingRowDto(
            partyId,
            partyCode,
            partyName,
            AmountIn(AgingBuckets.Current),
            AmountIn(AgingBuckets.Days0To30),
            AmountIn(AgingBuckets.Days31To60),
            AmountIn(AgingBuckets.Days61To90),
            AmountIn(AgingBuckets.Over90),
            byBucket.Values.Sum());
    }

    private sealed record OutstandingDocument(
        int PartyId,
        string PartyCode,
        string PartyName,
        DateOnly DueDate,
        decimal Outstanding);
}
