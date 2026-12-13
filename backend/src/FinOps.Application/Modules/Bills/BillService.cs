using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Bills.Dtos;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Documents;
using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Posting;
using FinOps.Domain.Payables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Bills;

/// <summary>
/// Vendor bills (FR-AP-002, FR-AP-004). The mirror of the invoice service: a draft is editable,
/// receiving it posts to the ledger and locks it, and a void reverses the posting journal.
/// </summary>
internal sealed class BillService : AllocatableDocumentServiceBase, IBillService
{
    private const string DocumentTypeName = nameof(VendorBill);

    private readonly IAppDbContext _dbContext;
    private readonly ICompanyService _companyService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public BillService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        ILedgerPostingService postingService,
        IFiscalPeriodResolver periodResolver,
        IPartyLookupService partyLookup,
        IDocumentNumberService documentNumberService,
        IDateTimeProvider dateTimeProvider,
        IAuditWriter auditWriter)
        : base(unitOfWork, postingService, periodResolver, partyLookup, documentNumberService, auditWriter)
    {
        _dbContext = dbContext;
        _companyService = companyService;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PagedResult<BillListItemDto>> ListAsync(
        BillListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var today = _dateTimeProvider.Today;

        var filtered = _dbContext.VendorBills
            .AsNoTracking()
            .WhereIf(query.VendorId.HasValue, bill => bill.VendorId == query.VendorId!.Value)
            .WhereIf(query.Status.HasValue, bill => bill.Status == query.Status!.Value)
            .WhereIf(query.FromDate.HasValue, bill => bill.DocumentDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, bill => bill.DocumentDate <= query.ToDate!.Value)
            .WhereIf(
                query.OverdueOnly,
                bill => bill.DueDate < today
                    && bill.TotalAmount > bill.AllocatedAmount
                    && (bill.Status == DocumentStatus.Issued || bill.Status == DocumentStatus.PartiallyPaid))
            .WhereIfHasText(
                query.Search,
                text => bill => bill.DocumentNumber.Contains(text)
                    || bill.Description.Contains(text)
                    || (bill.Reference != null && bill.Reference.Contains(text)));

        return await filtered
            .OrderByDescending(bill => bill.DocumentDate)
            .ThenByDescending(bill => bill.Id)
            .Select(bill => new BillListItemDto(
                bill.Id,
                bill.DocumentNumber,
                bill.VendorId,
                bill.Vendor!.Name,
                bill.DocumentDate,
                bill.DueDate,
                bill.Description,
                bill.TotalAmount,
                bill.AllocatedAmount,
                bill.TotalAmount - bill.AllocatedAmount,
                bill.Status,
                bill.DueDate < today
                    && bill.TotalAmount > bill.AllocatedAmount
                    && (bill.Status == DocumentStatus.Issued || bill.Status == DocumentStatus.PartiallyPaid)))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<BillDetailDto> GetAsync(int billId, CancellationToken cancellationToken)
    {
        var bill = await _dbContext.VendorBills
            .AsNoTracking()
            .Include(entity => entity.Vendor)
            .Include(entity => entity.Lines)
            .ThenInclude(line => line.Account)
            .FirstOrDefaultAsync(entity => entity.Id == billId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(bill, "Bill", billId);

        return await MapDetailAsync(resolved, cancellationToken);
    }

    public Task<BillDetailDto> CreateDraftAsync(SaveBillRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var companyId = await _companyService.GetCompanyIdAsync(token);
                await PartyLookup.EnsureVendorUsableAsync(request.VendorId, token);
                await EnsureLinesUsableAsync(request.Lines, token);

                var period = await PeriodResolver.GetOpenPeriodForDateAsync(request.DocumentDate, token);

                var billNumber = await DocumentNumberService.NextAsync(
                    DocumentNumberType.VendorBill,
                    request.DocumentDate.Year,
                    token);

                var bill = VendorBill.CreateDraft(
                    companyId,
                    request.VendorId,
                    billNumber,
                    request.DocumentDate,
                    request.DueDate,
                    period.Id,
                    request.Description,
                    request.Reference);

                bill.ReplaceLines(ToLineTuples(request.Lines));

                await UnitOfWork.Repository<VendorBill>().AddAsync(bill, token);
                await UnitOfWork.SaveChangesAsync(token);

                return await GetAsync(bill.Id, token);
            },
            cancellationToken);
    }

    public Task<BillDetailDto> UpdateDraftAsync(
        int billId,
        SaveBillRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var bill = await LoadForUpdateAsync(billId, request.RowVersion, token);
                await PartyLookup.EnsureVendorUsableAsync(request.VendorId, token);
                await EnsureLinesUsableAsync(request.Lines, token);

                var period = await PeriodResolver.GetOpenPeriodForDateAsync(request.DocumentDate, token);

                bill.ChangeVendor(request.VendorId);
                bill.UpdateHeader(
                    request.DocumentDate,
                    request.DueDate,
                    period.Id,
                    request.Description,
                    request.Reference);

                bill.ReplaceLines(ToLineTuples(request.Lines));

                await UnitOfWork.SaveChangesAsync(token);

                return await GetAsync(bill.Id, token);
            },
            cancellationToken);
    }

    public async Task DeleteDraftAsync(int billId, string? rowVersion, CancellationToken cancellationToken)
    {
        var bill = await LoadForUpdateAsync(billId, rowVersion, cancellationToken);
        bill.EnsureDraft();

        UnitOfWork.Repository<VendorBill>().Remove(bill);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task<BillDetailDto> ReceiveAsync(int billId, string? rowVersion, CancellationToken cancellationToken)
    {
        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var bill = await LoadForUpdateAsync(billId, rowVersion, token);
                var payableAccountId = await PostingService.GetControlAccountIdAsync(
                    ControlAccountCodes.AccountsPayable,
                    token);

                // Debit each expense line, credit Accounts Payable once.
                var lines = bill.Lines
                    .OrderBy(line => line.LineNumber)
                    .Select(line => new PostingLine(line.AccountId, line.Amount, 0m, line.Description))
                    .ToList();

                lines.Add(new PostingLine(payableAccountId, 0m, bill.TotalAmount, $"Bill {bill.DocumentNumber}"));

                await PostDocumentAsync(bill, JournalSource.VendorBill, DocumentTypeName, lines, token);

                return await GetAsync(bill.Id, token);
            },
            cancellationToken);
    }

    public Task<BillDetailDto> VoidAsync(int billId, VoidRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var bill = await LoadForUpdateAsync(billId, request.RowVersion, token);

                await VoidDocumentAsync(bill, DocumentTypeName, request.Reason, request.ReversalDate, token);

                return await GetAsync(bill.Id, token);
            },
            cancellationToken);
    }

    private async Task<VendorBill> LoadForUpdateAsync(
        int billId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var bill = await _dbContext.VendorBills
            .Include(entity => entity.Lines)
            .FirstOrDefaultAsync(entity => entity.Id == billId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(bill, "Bill", billId);
        UnitOfWork.Repository<VendorBill>().SetOriginalRowVersion(resolved, rowVersion);

        return resolved;
    }

    private async Task EnsureLinesUsableAsync(
        IEnumerable<SaveDocumentLineRequest> lines,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(lines);

        var accountIds = lines.Select(line => line.AccountId).Distinct().ToList();
        Guard.AgainstBrokenRule(accountIds.Count == 0, "A bill requires at least one line.");

        await PartyLookup.EnsureAccountsUsableAsync(accountIds, cancellationToken);
    }

    private async Task<BillDetailDto> MapDetailAsync(VendorBill bill, CancellationToken cancellationToken)
    {
        var journalNumber = bill.JournalId.HasValue
            ? await _dbContext.Journals
                .AsNoTracking()
                .Where(journal => journal.Id == bill.JournalId!.Value)
                .Select(journal => journal.JournalNumber)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var createdByName = string.IsNullOrWhiteSpace(bill.CreatedBy)
            ? null
            : await _dbContext.UserReferences
                .AsNoTracking()
                .Where(user => user.Id == bill.CreatedBy)
                .Select(user => user.FullName)
                .FirstOrDefaultAsync(cancellationToken);

        var lines = bill.Lines
            .OrderBy(line => line.LineNumber)
            .Select(line => new DocumentLineDto(
                line.Id,
                line.LineNumber,
                line.AccountId,
                line.Account?.AccountCode ?? string.Empty,
                line.Account?.Name ?? string.Empty,
                line.Description,
                line.Quantity,
                line.UnitPrice,
                line.Amount))
            .ToList();

        return new BillDetailDto(
            bill.Id,
            bill.DocumentNumber,
            bill.VendorId,
            bill.Vendor?.VendorCode ?? string.Empty,
            bill.Vendor?.Name ?? string.Empty,
            bill.DocumentDate,
            bill.DueDate,
            bill.FiscalPeriodId,
            bill.Description,
            bill.Reference,
            bill.TotalAmount,
            bill.AllocatedAmount,
            bill.OutstandingAmount,
            bill.Status,
            bill.JournalId,
            journalNumber,
            bill.VoidReason,
            createdByName,
            bill.CreatedAtUtc,
            bill.RowVersion is null ? string.Empty : Convert.ToBase64String(bill.RowVersion),
            lines);
    }

    private static IEnumerable<(int AccountId, string Description, decimal Quantity, decimal UnitPrice)> ToLineTuples(
        IEnumerable<SaveDocumentLineRequest> lines)
    {
        return lines.Select(line => (line.AccountId, line.Description, line.Quantity, line.UnitPrice));
    }
}
