using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Posting;
using FinOps.Application.Modules.Receipts.Dtos;
using FinOps.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Receipts;

/// <summary>
/// Customer receipts (FR-AR-003, FR-AR-004). A receipt posts the moment it is recorded. Matching
/// it to invoices is a sub-ledger operation: it moves what is outstanding without producing a
/// further ledger entry, because Accounts Receivable was already credited when the cash posted.
/// </summary>
internal sealed class ReceiptService : IReceiptService
{
    private const string DocumentTypeName = nameof(Receipt);

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly ILedgerPostingService _postingService;
    private readonly IFiscalPeriodResolver _periodResolver;
    private readonly IPartyLookupService _partyLookup;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IAuditWriter _auditWriter;

    public ReceiptService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        ILedgerPostingService postingService,
        IFiscalPeriodResolver periodResolver,
        IPartyLookupService partyLookup,
        IDocumentNumberService documentNumberService,
        IAuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _postingService = postingService;
        _periodResolver = periodResolver;
        _partyLookup = partyLookup;
        _documentNumberService = documentNumberService;
        _auditWriter = auditWriter;
    }

    public async Task<PagedResult<ReceiptListItemDto>> ListAsync(
        ReceiptListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.Receipts
            .AsNoTracking()
            .WhereIf(query.CustomerId.HasValue, receipt => receipt.CustomerId == query.CustomerId!.Value)
            .WhereIf(query.Status.HasValue, receipt => receipt.Status == query.Status!.Value)
            .WhereIf(query.FromDate.HasValue, receipt => receipt.ReceiptDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, receipt => receipt.ReceiptDate <= query.ToDate!.Value)
            .WhereIf(
                query.UnallocatedOnly,
                receipt => receipt.Amount > receipt.AllocatedAmount && receipt.Status == PostingStatus.Posted)
            .WhereIfHasText(
                query.Search,
                text => receipt => receipt.ReceiptNumber.Contains(text)
                    || (receipt.Reference != null && receipt.Reference.Contains(text)));

        return await filtered
            .OrderByDescending(receipt => receipt.ReceiptDate)
            .ThenByDescending(receipt => receipt.Id)
            .Select(receipt => new ReceiptListItemDto(
                receipt.Id,
                receipt.ReceiptNumber,
                receipt.CustomerId,
                receipt.Customer!.Name,
                receipt.ReceiptDate,
                receipt.BankAccount!.AccountName,
                receipt.Amount,
                receipt.AllocatedAmount,
                receipt.Amount - receipt.AllocatedAmount,
                receipt.Status))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<ReceiptDetailDto> GetAsync(int receiptId, CancellationToken cancellationToken)
    {
        var receipt = await _dbContext.Receipts
            .AsNoTracking()
            .Include(entity => entity.Customer)
            .Include(entity => entity.BankAccount)
            .Include(entity => entity.Allocations)
            .ThenInclude(allocation => allocation.CustomerInvoice)
            .FirstOrDefaultAsync(entity => entity.Id == receiptId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(receipt, "Receipt", receiptId);

        return await MapDetailAsync(resolved, cancellationToken);
    }

    public Task<ReceiptDetailDto> RecordAsync(
        RecordReceiptRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var companyId = await _companyService.GetCompanyIdAsync(token);
                await _partyLookup.EnsureCustomerUsableAsync(request.CustomerId, token);
                await _partyLookup.EnsureBankAccountUsableAsync(request.BankAccountId, token);

                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.ReceiptDate, token);

                var receiptNumber = await _documentNumberService.NextAsync(
                    DocumentNumberType.Receipt,
                    request.ReceiptDate.Year,
                    token);

                var receipt = Receipt.Create(
                    companyId,
                    request.CustomerId,
                    receiptNumber,
                    request.ReceiptDate,
                    period.Id,
                    request.BankAccountId,
                    request.Amount,
                    request.Reference,
                    request.Notes);

                await _unitOfWork.Repository<Receipt>().AddAsync(receipt, token);

                // Saved first so the ledger journal can record which receipt produced it.
                await _unitOfWork.SaveChangesAsync(token);

                await ApplyRequestedAllocationsAsync(receipt, request.Allocations, token);

                var bankLedgerAccountId = await _partyLookup.GetBankLedgerAccountIdAsync(
                    request.BankAccountId,
                    token);

                var receivableAccountId = await _postingService.GetControlAccountIdAsync(
                    ControlAccountCodes.AccountsReceivable,
                    token);

                // Cash in, receivable down.
                var lines = new List<PostingLine>
                {
                    new(bankLedgerAccountId, receipt.Amount, 0m, $"Receipt {receipt.ReceiptNumber}"),
                    new(receivableAccountId, 0m, receipt.Amount, $"Receipt {receipt.ReceiptNumber}")
                };

                var journal = await _postingService.PostAsync(
                    JournalSource.Receipt,
                    DocumentTypeName,
                    receipt.Id,
                    receipt.ReceiptNumber,
                    receipt.ReceiptDate,
                    period,
                    $"Receipt {receipt.ReceiptNumber}",
                    lines,
                    token);

                receipt.MarkPosted(journal.Id);
                await _unitOfWork.SaveChangesAsync(token);

                await _auditWriter.WriteAsync(
                    AuditAction.Posted,
                    DocumentTypeName,
                    receipt.Id.ToEntityId(),
                    $"{receipt.ReceiptNumber} recorded for {receipt.Amount:N2} and posted as {journal.JournalNumber}.",
                    token);

                return await GetAsync(receipt.Id, token);
            },
            cancellationToken);
    }

    public Task<ReceiptDetailDto> AllocateAsync(
        int receiptId,
        ReceiptAllocationRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var receipt = await LoadForUpdateAsync(receiptId, rowVersion: null, token);
                var invoice = await LoadInvoiceForUpdateAsync(request.CustomerInvoiceId, token);

                // Both sides apply their own limit, so neither can be over-allocated.
                receipt.Allocate(invoice, request.Amount);
                await _unitOfWork.SaveChangesAsync(token);

                await _auditWriter.WriteAsync(
                    AuditAction.Updated,
                    DocumentTypeName,
                    receipt.Id.ToEntityId(),
                    $"{request.Amount:N2} of {receipt.ReceiptNumber} allocated to {invoice.DocumentNumber}.",
                    token);

                return await GetAsync(receipt.Id, token);
            },
            cancellationToken);
    }

    public Task<ReceiptDetailDto> RemoveAllocationAsync(
        int receiptId,
        int allocationId,
        CancellationToken cancellationToken)
    {
        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var receipt = await LoadForUpdateAsync(receiptId, rowVersion: null, token);

                var allocation = receipt.Allocations.FirstOrDefault(candidate => candidate.Id == allocationId);
                if (allocation is null)
                {
                    throw new NotFoundException("Allocation", allocationId);
                }

                var invoice = await LoadInvoiceForUpdateAsync(allocation.CustomerInvoiceId, token);

                receipt.RemoveAllocation(allocation, invoice);
                await _unitOfWork.SaveChangesAsync(token);

                await _auditWriter.WriteAsync(
                    AuditAction.Updated,
                    DocumentTypeName,
                    receipt.Id.ToEntityId(),
                    $"Allocation of {allocation.AllocatedAmount:N2} released from {invoice.DocumentNumber}.",
                    token);

                return await GetAsync(receipt.Id, token);
            },
            cancellationToken);
    }

    public Task<ReceiptDetailDto> VoidAsync(
        int receiptId,
        VoidRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var receipt = await LoadForUpdateAsync(receiptId, request.RowVersion, token);

                // The aggregate refuses this while allocations remain, so releasing them first
                // is a deliberate step for the user rather than a silent cascade.
                receipt.Void(request.Reason);

                Guard.AgainstConflict(
                    !receipt.JournalId.HasValue,
                    ErrorMessages.For(ErrorMessages.DocumentNotPosted, receipt.ReceiptNumber));

                await _postingService.ReverseAsync(
                    receipt.JournalId!.Value,
                    request.ReversalDate ?? receipt.ReceiptDate,
                    request.Reason,
                    token);

                await _unitOfWork.SaveChangesAsync(token);

                await _auditWriter.WriteAsync(
                    AuditAction.Voided,
                    DocumentTypeName,
                    receipt.Id.ToEntityId(),
                    $"{receipt.ReceiptNumber} voided. Reason: {request.Reason}",
                    token);

                return await GetAsync(receipt.Id, token);
            },
            cancellationToken);
    }

    private async Task ApplyRequestedAllocationsAsync(
        Receipt receipt,
        IEnumerable<ReceiptAllocationRequest> allocations,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(allocations);

        var requested = allocations.ToList();
        if (requested.Count == 0)
        {
            return;
        }

        var invoiceIds = requested.Select(allocation => allocation.CustomerInvoiceId).Distinct().ToList();

        Guard.AgainstBrokenRule(
            invoiceIds.Count != requested.Count,
            "The same invoice cannot be allocated twice on one receipt.");

        // One query for every invoice involved rather than one per allocation.
        var invoices = await _dbContext.CustomerInvoices
            .Where(invoice => invoiceIds.Contains(invoice.Id))
            .ToListAsync(cancellationToken);

        foreach (var allocation in requested)
        {
            var invoice = invoices.FirstOrDefault(candidate => candidate.Id == allocation.CustomerInvoiceId);
            var resolved = Guard.AgainstMissingEntity(invoice, "Invoice", allocation.CustomerInvoiceId);

            receipt.Allocate(resolved, allocation.Amount);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Receipt> LoadForUpdateAsync(
        int receiptId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var receipt = await _dbContext.Receipts
            .Include(entity => entity.Allocations)
            .FirstOrDefaultAsync(entity => entity.Id == receiptId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(receipt, "Receipt", receiptId);
        _unitOfWork.Repository<Receipt>().SetOriginalRowVersion(resolved, rowVersion);

        return resolved;
    }

    private async Task<CustomerInvoice> LoadInvoiceForUpdateAsync(
        int invoiceId,
        CancellationToken cancellationToken)
    {
        var invoice = await _dbContext.CustomerInvoices
            .FirstOrDefaultAsync(entity => entity.Id == invoiceId, cancellationToken);

        return Guard.AgainstMissingEntity(invoice, "Invoice", invoiceId);
    }

    private async Task<ReceiptDetailDto> MapDetailAsync(Receipt receipt, CancellationToken cancellationToken)
    {
        var journalNumber = receipt.JournalId.HasValue
            ? await _dbContext.Journals
                .AsNoTracking()
                .Where(journal => journal.Id == receipt.JournalId!.Value)
                .Select(journal => journal.JournalNumber)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var createdByName = string.IsNullOrWhiteSpace(receipt.CreatedBy)
            ? null
            : await _dbContext.UserReferences
                .AsNoTracking()
                .Where(user => user.Id == receipt.CreatedBy)
                .Select(user => user.FullName)
                .FirstOrDefaultAsync(cancellationToken);

        var allocations = receipt.Allocations
            .Select(allocation => new ReceiptAllocationDto(
                allocation.Id,
                allocation.CustomerInvoiceId,
                allocation.CustomerInvoice?.DocumentNumber ?? string.Empty,
                allocation.CustomerInvoice?.DocumentDate ?? default,
                allocation.CustomerInvoice?.DueDate ?? default,
                allocation.CustomerInvoice?.TotalAmount ?? 0m,
                allocation.AllocatedAmount))
            .OrderBy(allocation => allocation.InvoiceNumber)
            .ToList();

        return new ReceiptDetailDto(
            receipt.Id,
            receipt.ReceiptNumber,
            receipt.CustomerId,
            receipt.Customer?.CustomerCode ?? string.Empty,
            receipt.Customer?.Name ?? string.Empty,
            receipt.ReceiptDate,
            receipt.FiscalPeriodId,
            receipt.BankAccountId,
            receipt.BankAccount?.AccountName ?? string.Empty,
            receipt.Amount,
            receipt.AllocatedAmount,
            receipt.UnallocatedAmount,
            receipt.Status,
            receipt.JournalId,
            journalNumber,
            receipt.Reference,
            receipt.Notes,
            receipt.VoidReason,
            createdByName,
            receipt.CreatedAtUtc,
            receipt.RowVersion is null ? string.Empty : Convert.ToBase64String(receipt.RowVersion),
            allocations);
    }
}
