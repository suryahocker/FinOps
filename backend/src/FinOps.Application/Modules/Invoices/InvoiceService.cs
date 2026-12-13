using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Documents;
using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Invoices.Dtos;
using FinOps.Application.Modules.Posting;
using FinOps.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Invoices;

/// <summary>
/// Customer invoices (FR-AR-002, FR-AR-004). A draft is freely editable; issuing it posts to the
/// ledger and locks it, after which only a reversal-backed void can undo it (BR-004).
/// </summary>
internal sealed class InvoiceService : AllocatableDocumentServiceBase, IInvoiceService
{
    private const string DocumentTypeName = nameof(CustomerInvoice);

    private readonly IAppDbContext _dbContext;
    private readonly ICompanyService _companyService;
    private readonly IDateTimeProvider _dateTimeProvider;

    public InvoiceService(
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

    public async Task<PagedResult<InvoiceListItemDto>> ListAsync(
        InvoiceListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var today = _dateTimeProvider.Today;

        var filtered = _dbContext.CustomerInvoices
            .AsNoTracking()
            .WhereIf(query.CustomerId.HasValue, invoice => invoice.CustomerId == query.CustomerId!.Value)
            .WhereIf(query.Status.HasValue, invoice => invoice.Status == query.Status!.Value)
            .WhereIf(query.FromDate.HasValue, invoice => invoice.DocumentDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, invoice => invoice.DocumentDate <= query.ToDate!.Value)
            .WhereIf(
                query.OverdueOnly,
                invoice => invoice.DueDate < today
                    && invoice.TotalAmount > invoice.AllocatedAmount
                    && (invoice.Status == DocumentStatus.Issued || invoice.Status == DocumentStatus.PartiallyPaid))
            .WhereIfHasText(
                query.Search,
                text => invoice => invoice.DocumentNumber.Contains(text)
                    || invoice.Description.Contains(text)
                    || (invoice.Reference != null && invoice.Reference.Contains(text)));

        return await filtered
            .OrderByDescending(invoice => invoice.DocumentDate)
            .ThenByDescending(invoice => invoice.Id)
            .Select(invoice => new InvoiceListItemDto(
                invoice.Id,
                invoice.DocumentNumber,
                invoice.CustomerId,
                invoice.Customer!.Name,
                invoice.DocumentDate,
                invoice.DueDate,
                invoice.Description,
                invoice.TotalAmount,
                invoice.AllocatedAmount,
                invoice.TotalAmount - invoice.AllocatedAmount,
                invoice.Status,
                invoice.DueDate < today
                    && invoice.TotalAmount > invoice.AllocatedAmount
                    && (invoice.Status == DocumentStatus.Issued || invoice.Status == DocumentStatus.PartiallyPaid)))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<InvoiceDetailDto> GetAsync(int invoiceId, CancellationToken cancellationToken)
    {
        var invoice = await _dbContext.CustomerInvoices
            .AsNoTracking()
            .Include(entity => entity.Customer)
            .Include(entity => entity.Lines)
            .ThenInclude(line => line.Account)
            .FirstOrDefaultAsync(entity => entity.Id == invoiceId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(invoice, "Invoice", invoiceId);

        return await MapDetailAsync(resolved, cancellationToken);
    }

    public Task<InvoiceDetailDto> CreateDraftAsync(
        SaveInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var companyId = await _companyService.GetCompanyIdAsync(token);
                await PartyLookup.EnsureCustomerUsableAsync(request.CustomerId, token);
                await EnsureLinesUsableAsync(request.Lines, token);

                // The period must exist for the document date even on a draft, so the invoice
                // cannot be created against a date no period covers.
                var period = await PeriodResolver.GetOpenPeriodForDateAsync(request.DocumentDate, token);

                var invoiceNumber = await DocumentNumberService.NextAsync(
                    DocumentNumberType.CustomerInvoice,
                    request.DocumentDate.Year,
                    token);

                var invoice = CustomerInvoice.CreateDraft(
                    companyId,
                    request.CustomerId,
                    invoiceNumber,
                    request.DocumentDate,
                    request.DueDate,
                    period.Id,
                    request.Description,
                    request.Reference);

                invoice.ReplaceLines(ToLineTuples(request.Lines));

                await UnitOfWork.Repository<CustomerInvoice>().AddAsync(invoice, token);
                await UnitOfWork.SaveChangesAsync(token);

                return await GetAsync(invoice.Id, token);
            },
            cancellationToken);
    }

    public Task<InvoiceDetailDto> UpdateDraftAsync(
        int invoiceId,
        SaveInvoiceRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var invoice = await LoadForUpdateAsync(invoiceId, request.RowVersion, token);
                await PartyLookup.EnsureCustomerUsableAsync(request.CustomerId, token);
                await EnsureLinesUsableAsync(request.Lines, token);

                var period = await PeriodResolver.GetOpenPeriodForDateAsync(request.DocumentDate, token);

                invoice.ChangeCustomer(request.CustomerId);
                invoice.UpdateHeader(
                    request.DocumentDate,
                    request.DueDate,
                    period.Id,
                    request.Description,
                    request.Reference);

                invoice.ReplaceLines(ToLineTuples(request.Lines));

                await UnitOfWork.SaveChangesAsync(token);

                return await GetAsync(invoice.Id, token);
            },
            cancellationToken);
    }

    public async Task DeleteDraftAsync(int invoiceId, string? rowVersion, CancellationToken cancellationToken)
    {
        var invoice = await LoadForUpdateAsync(invoiceId, rowVersion, cancellationToken);
        invoice.EnsureDraft();

        UnitOfWork.Repository<CustomerInvoice>().Remove(invoice);
        await UnitOfWork.SaveChangesAsync(cancellationToken);
    }

    public Task<InvoiceDetailDto> IssueAsync(
        int invoiceId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var invoice = await LoadForUpdateAsync(invoiceId, rowVersion, token);
                var receivableAccountId = await PostingService.GetControlAccountIdAsync(
                    ControlAccountCodes.AccountsReceivable,
                    token);

                // Debit Accounts Receivable once, credit each revenue line.
                var lines = new List<PostingLine>
                {
                    new(receivableAccountId, invoice.TotalAmount, 0m, $"Invoice {invoice.DocumentNumber}")
                };

                lines.AddRange(invoice.Lines
                    .OrderBy(line => line.LineNumber)
                    .Select(line => new PostingLine(line.AccountId, 0m, line.Amount, line.Description)));

                await PostDocumentAsync(invoice, JournalSource.CustomerInvoice, DocumentTypeName, lines, token);

                return await GetAsync(invoice.Id, token);
            },
            cancellationToken);
    }

    public Task<InvoiceDetailDto> VoidAsync(
        int invoiceId,
        VoidRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return UnitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var invoice = await LoadForUpdateAsync(invoiceId, request.RowVersion, token);

                await VoidDocumentAsync(
                    invoice,
                    DocumentTypeName,
                    request.Reason,
                    request.ReversalDate,
                    token);

                return await GetAsync(invoice.Id, token);
            },
            cancellationToken);
    }

    private async Task<CustomerInvoice> LoadForUpdateAsync(
        int invoiceId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var invoice = await _dbContext.CustomerInvoices
            .Include(entity => entity.Lines)
            .FirstOrDefaultAsync(entity => entity.Id == invoiceId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(invoice, "Invoice", invoiceId);
        UnitOfWork.Repository<CustomerInvoice>().SetOriginalRowVersion(resolved, rowVersion);

        return resolved;
    }

    private async Task EnsureLinesUsableAsync(
        IEnumerable<SaveDocumentLineRequest> lines,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(lines);

        var accountIds = lines.Select(line => line.AccountId).Distinct().ToList();
        Guard.AgainstBrokenRule(accountIds.Count == 0, "An invoice requires at least one line.");

        await PartyLookup.EnsureAccountsUsableAsync(accountIds, cancellationToken);
    }

    private async Task<InvoiceDetailDto> MapDetailAsync(
        CustomerInvoice invoice,
        CancellationToken cancellationToken)
    {
        var journalNumber = invoice.JournalId.HasValue
            ? await _dbContext.Journals
                .AsNoTracking()
                .Where(journal => journal.Id == invoice.JournalId!.Value)
                .Select(journal => journal.JournalNumber)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var createdByName = string.IsNullOrWhiteSpace(invoice.CreatedBy)
            ? null
            : await _dbContext.UserReferences
                .AsNoTracking()
                .Where(user => user.Id == invoice.CreatedBy)
                .Select(user => user.FullName)
                .FirstOrDefaultAsync(cancellationToken);

        var lines = invoice.Lines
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

        return new InvoiceDetailDto(
            invoice.Id,
            invoice.DocumentNumber,
            invoice.CustomerId,
            invoice.Customer?.CustomerCode ?? string.Empty,
            invoice.Customer?.Name ?? string.Empty,
            invoice.DocumentDate,
            invoice.DueDate,
            invoice.FiscalPeriodId,
            invoice.Description,
            invoice.Reference,
            invoice.TotalAmount,
            invoice.AllocatedAmount,
            invoice.OutstandingAmount,
            invoice.Status,
            invoice.JournalId,
            journalNumber,
            invoice.VoidReason,
            createdByName,
            invoice.CreatedAtUtc,
            invoice.RowVersion is null ? string.Empty : Convert.ToBase64String(invoice.RowVersion),
            lines);
    }

    private static IEnumerable<(int AccountId, string Description, decimal Quantity, decimal UnitPrice)> ToLineTuples(
        IEnumerable<SaveDocumentLineRequest> lines)
    {
        return lines.Select(line => (line.AccountId, line.Description, line.Quantity, line.UnitPrice));
    }
}
