using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Payments.Dtos;
using FinOps.Application.Modules.Posting;
using FinOps.Domain.Accounting;
using FinOps.Domain.Payables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Payments;

/// <summary>
/// Outgoing payments (FR-AP-003, FR-AP-004). Money leaving the company travels the same
/// maker-checker path as a journal, and posting settles every allocated bill inside the same
/// transaction as the ledger entry (BR-011).
/// </summary>
internal sealed class PaymentService : IPaymentService
{
    private const string DocumentTypeName = nameof(Payment);

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly ILedgerPostingService _postingService;
    private readonly IFiscalPeriodResolver _periodResolver;
    private readonly IPartyLookupService _partyLookup;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditWriter _auditWriter;

    public PaymentService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        ILedgerPostingService postingService,
        IFiscalPeriodResolver periodResolver,
        IPartyLookupService partyLookup,
        IDocumentNumberService documentNumberService,
        ICurrentUser currentUser,
        IDateTimeProvider dateTimeProvider,
        IAuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _postingService = postingService;
        _periodResolver = periodResolver;
        _partyLookup = partyLookup;
        _documentNumberService = documentNumberService;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
        _auditWriter = auditWriter;
    }

    public async Task<PagedResult<PaymentListItemDto>> ListAsync(
        PaymentListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.Payments
            .AsNoTracking()
            .WhereIf(query.VendorId.HasValue, payment => payment.VendorId == query.VendorId!.Value)
            .WhereIf(query.Status.HasValue, payment => payment.Status == query.Status!.Value)
            .WhereIf(query.FromDate.HasValue, payment => payment.PaymentDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, payment => payment.PaymentDate <= query.ToDate!.Value)
            .WhereIfHasText(
                query.Search,
                text => payment => payment.PaymentNumber.Contains(text)
                    || (payment.Reference != null && payment.Reference.Contains(text)));

        return await filtered
            .OrderByDescending(payment => payment.PaymentDate)
            .ThenByDescending(payment => payment.Id)
            .Select(payment => new PaymentListItemDto(
                payment.Id,
                payment.PaymentNumber,
                payment.VendorId,
                payment.Vendor!.Name,
                payment.PaymentDate,
                payment.BankAccount!.AccountName,
                payment.Amount,
                payment.Status,
                _dbContext.UserReferences
                    .Where(user => user.Id == payment.CreatedBy)
                    .Select(user => user.FullName)
                    .FirstOrDefault()))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<PaymentDetailDto> GetAsync(int paymentId, CancellationToken cancellationToken)
    {
        var payment = await _dbContext.Payments
            .AsNoTracking()
            .Include(entity => entity.Vendor)
            .Include(entity => entity.BankAccount)
            .Include(entity => entity.FiscalPeriod)
            .Include(entity => entity.Allocations)
            .ThenInclude(allocation => allocation.VendorBill)
            .FirstOrDefaultAsync(entity => entity.Id == paymentId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(payment, "Payment", paymentId);

        return await MapDetailAsync(resolved, cancellationToken);
    }

    public Task<PaymentDetailDto> CreateDraftAsync(
        SavePaymentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var companyId = await _companyService.GetCompanyIdAsync(token);
                await _partyLookup.EnsureVendorUsableAsync(request.VendorId, token);
                await _partyLookup.EnsureBankAccountUsableAsync(request.BankAccountId, token);

                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.PaymentDate, token);

                var paymentNumber = await _documentNumberService.NextAsync(
                    DocumentNumberType.Payment,
                    request.PaymentDate.Year,
                    token);

                var payment = Payment.CreateDraft(
                    companyId,
                    request.VendorId,
                    paymentNumber,
                    request.PaymentDate,
                    period.Id,
                    request.BankAccountId,
                    request.Reference,
                    request.Notes);

                var bills = await LoadBillsAsync(request.Allocations, token);
                payment.ReplaceAllocations(ToAllocationTuples(request.Allocations, bills));

                await _unitOfWork.Repository<Payment>().AddAsync(payment, token);
                await _unitOfWork.SaveChangesAsync(token);

                return await GetAsync(payment.Id, token);
            },
            cancellationToken);
    }

    public Task<PaymentDetailDto> UpdateDraftAsync(
        int paymentId,
        SavePaymentRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var payment = await LoadForUpdateAsync(paymentId, request.RowVersion, token);
                await _partyLookup.EnsureBankAccountUsableAsync(request.BankAccountId, token);

                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.PaymentDate, token);

                payment.UpdateHeader(
                    request.PaymentDate,
                    period.Id,
                    request.BankAccountId,
                    request.Reference,
                    request.Notes);

                var bills = await LoadBillsAsync(request.Allocations, token);
                payment.ReplaceAllocations(ToAllocationTuples(request.Allocations, bills));

                await _unitOfWork.SaveChangesAsync(token);

                return await GetAsync(payment.Id, token);
            },
            cancellationToken);
    }

    public async Task DeleteDraftAsync(int paymentId, string? rowVersion, CancellationToken cancellationToken)
    {
        var payment = await LoadForUpdateAsync(paymentId, rowVersion, cancellationToken);
        payment.EnsureDraft();

        _unitOfWork.Repository<Payment>().Remove(payment);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<PaymentDetailDto> SubmitAsync(
        int paymentId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var payment = await LoadForUpdateAsync(paymentId, rowVersion, cancellationToken);

        payment.Submit(_currentUser.RequireUserId(), _dateTimeProvider.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await WriteAuditAsync(payment, AuditAction.Submitted, "Submitted for approval.", cancellationToken);

        return await GetAsync(payment.Id, cancellationToken);
    }

    public async Task<PaymentDetailDto> ApproveAsync(
        int paymentId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var payment = await LoadForUpdateAsync(paymentId, rowVersion, cancellationToken);
        var userId = _currentUser.RequireUserId();

        try
        {
            payment.Approve(userId, _dateTimeProvider.UtcNow);
        }
        catch (SelfApprovalNotAllowed)
        {
            // The refused attempt is itself auditable.
            await WriteAuditAsync(
                payment,
                AuditAction.SelfApprovalBlocked,
                "A self-approval attempt was refused.",
                cancellationToken);

            throw;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await WriteAuditAsync(payment, AuditAction.Approved, "Approved for release.", cancellationToken);

        return await GetAsync(payment.Id, cancellationToken);
    }

    public async Task<PaymentDetailDto> RejectAsync(
        int paymentId,
        RejectRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var payment = await LoadForUpdateAsync(paymentId, request.RowVersion, cancellationToken);

        payment.Reject(_currentUser.RequireUserId(), request.Reason);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await WriteAuditAsync(
            payment,
            AuditAction.Rejected,
            $"Returned to draft. Reason: {request.Reason}",
            cancellationToken);

        return await GetAsync(payment.Id, cancellationToken);
    }

    public Task<PaymentDetailDto> PostAsync(
        int paymentId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var payment = await LoadForUpdateAsync(paymentId, rowVersion, token);
                var period = await LoadPeriodAsync(payment.FiscalPeriodId, token);

                var billIds = payment.Allocations.Select(allocation => allocation.VendorBillId).ToList();
                var bills = await _dbContext.VendorBills
                    .Where(bill => billIds.Contains(bill.Id))
                    .ToListAsync(token);

                var payableAccountId = await _postingService.GetControlAccountIdAsync(
                    ControlAccountCodes.AccountsPayable,
                    token);

                var bankLedgerAccountId = await _partyLookup.GetBankLedgerAccountIdAsync(
                    payment.BankAccountId,
                    token);

                // Payable down, cash out.
                var lines = new List<PostingLine>
                {
                    new(payableAccountId, payment.Amount, 0m, $"Payment {payment.PaymentNumber}"),
                    new(bankLedgerAccountId, 0m, payment.Amount, $"Payment {payment.PaymentNumber}")
                };

                // The journal is written first so the payment reaches Posted and gains its
                // journal id in one save: CK_Payments_PostStamp requires both together.
                var journal = await _postingService.PostAsync(
                    JournalSource.Payment,
                    DocumentTypeName,
                    payment.Id,
                    payment.PaymentNumber,
                    payment.PaymentDate,
                    period,
                    $"Payment {payment.PaymentNumber}",
                    lines,
                    token);

                payment.Post(_currentUser.RequireUserId(), _dateTimeProvider.UtcNow, period, bills);
                payment.MarkPosted(journal.Id);

                await _unitOfWork.SaveChangesAsync(token);

                await WriteAuditAsync(
                    payment,
                    AuditAction.Posted,
                    $"Released and posted as {journal.JournalNumber}.",
                    token);

                return await GetAsync(payment.Id, token);
            },
            cancellationToken);
    }

    public Task<PaymentDetailDto> VoidAsync(
        int paymentId,
        VoidRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var payment = await LoadForUpdateAsync(paymentId, request.RowVersion, token);

                var billIds = payment.Allocations.Select(allocation => allocation.VendorBillId).ToList();
                var bills = await _dbContext.VendorBills
                    .Where(bill => billIds.Contains(bill.Id))
                    .ToListAsync(token);

                // Releases the bills it settled, so their outstanding balances return.
                payment.Void(request.Reason, bills);

                Guard.AgainstConflict(
                    !payment.JournalId.HasValue,
                    ErrorMessages.For(ErrorMessages.DocumentNotPosted, payment.PaymentNumber));

                await _postingService.ReverseAsync(
                    payment.JournalId!.Value,
                    request.ReversalDate ?? payment.PaymentDate,
                    request.Reason,
                    token);

                await _unitOfWork.SaveChangesAsync(token);

                await WriteAuditAsync(
                    payment,
                    AuditAction.Voided,
                    $"Voided. Reason: {request.Reason}",
                    token);

                return await GetAsync(payment.Id, token);
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<PendingPaymentDto>> ListPendingApprovalsAsync(
        CancellationToken cancellationToken)
    {
        var userId = _currentUser.UserId;

        return await _dbContext.Payments
            .AsNoTracking()
            .Where(payment => payment.Status == PaymentStatus.Submitted)
            .Where(payment => payment.CreatedBy != userId && payment.SubmittedBy != userId)
            .OrderBy(payment => payment.SubmittedAtUtc)
            .Select(payment => new PendingPaymentDto(
                payment.Id,
                payment.PaymentNumber,
                payment.Vendor!.Name,
                payment.PaymentDate,
                payment.Amount,
                _dbContext.UserReferences
                    .Where(user => user.Id == payment.SubmittedBy)
                    .Select(user => user.FullName)
                    .FirstOrDefault(),
                payment.SubmittedAtUtc))
            .ToListAsync(cancellationToken);
    }

    private async Task<List<VendorBill>> LoadBillsAsync(
        IEnumerable<PaymentAllocationRequest> allocations,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(allocations);

        var billIds = allocations.Select(allocation => allocation.VendorBillId).Distinct().ToList();
        Guard.AgainstBrokenRule(billIds.Count == 0, "A payment requires at least one bill allocation.");

        // One query for every bill involved rather than one per allocation.
        var bills = await _dbContext.VendorBills
            .AsNoTracking()
            .Where(bill => billIds.Contains(bill.Id))
            .ToListAsync(cancellationToken);

        var missingId = billIds.Except(bills.Select(bill => bill.Id)).FirstOrDefault();
        if (missingId != 0)
        {
            throw new NotFoundException("Bill", missingId);
        }

        return bills;
    }

    private static IEnumerable<(VendorBill Bill, decimal Amount)> ToAllocationTuples(
        IEnumerable<PaymentAllocationRequest> allocations,
        IReadOnlyCollection<VendorBill> bills)
    {
        return allocations.Select(allocation =>
            (bills.First(bill => bill.Id == allocation.VendorBillId), allocation.Amount));
    }

    private async Task<Payment> LoadForUpdateAsync(
        int paymentId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var payment = await _dbContext.Payments
            .Include(entity => entity.Allocations)
            .FirstOrDefaultAsync(entity => entity.Id == paymentId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(payment, "Payment", paymentId);
        _unitOfWork.Repository<Payment>().SetOriginalRowVersion(resolved, rowVersion);

        return resolved;
    }

    private async Task<Domain.Organization.FiscalPeriod> LoadPeriodAsync(
        int fiscalPeriodId,
        CancellationToken cancellationToken)
    {
        var period = await _dbContext.FiscalPeriods
            .FirstOrDefaultAsync(candidate => candidate.Id == fiscalPeriodId, cancellationToken);

        return Guard.AgainstMissingEntity(period, "Accounting period", fiscalPeriodId);
    }

    private Task WriteAuditAsync(
        Payment payment,
        string action,
        string details,
        CancellationToken cancellationToken)
    {
        return _auditWriter.WriteAsync(
            action,
            DocumentTypeName,
            payment.Id.ToEntityId(),
            $"{payment.PaymentNumber}: {details}",
            cancellationToken);
    }

    private async Task<PaymentDetailDto> MapDetailAsync(Payment payment, CancellationToken cancellationToken)
    {
        var userIds = new[] { payment.CreatedBy, payment.SubmittedBy, payment.ApprovedBy, payment.PostedBy }
            .Where(userId => !string.IsNullOrWhiteSpace(userId))
            .Select(userId => userId!)
            .Distinct()
            .ToList();

        var names = userIds.Count == 0
            ? new Dictionary<string, string>(StringComparer.Ordinal)
            : await _dbContext.UserReferences
                .AsNoTracking()
                .Where(user => userIds.Contains(user.Id))
                .ToDictionaryAsync(user => user.Id, user => user.FullName, StringComparer.Ordinal, cancellationToken);

        var journalNumber = payment.JournalId.HasValue
            ? await _dbContext.Journals
                .AsNoTracking()
                .Where(journal => journal.Id == payment.JournalId!.Value)
                .Select(journal => journal.JournalNumber)
                .FirstOrDefaultAsync(cancellationToken)
            : null;

        var allocations = payment.Allocations
            .Select(allocation => new PaymentAllocationDto(
                allocation.Id,
                allocation.VendorBillId,
                allocation.VendorBill?.DocumentNumber ?? string.Empty,
                allocation.VendorBill?.DocumentDate ?? default,
                allocation.VendorBill?.DueDate ?? default,
                allocation.VendorBill?.TotalAmount ?? 0m,
                allocation.VendorBill?.OutstandingAmount ?? 0m,
                allocation.AllocatedAmount))
            .OrderBy(allocation => allocation.BillNumber)
            .ToList();

        return new PaymentDetailDto(
            payment.Id,
            payment.PaymentNumber,
            payment.VendorId,
            payment.Vendor?.VendorCode ?? string.Empty,
            payment.Vendor?.Name ?? string.Empty,
            payment.PaymentDate,
            payment.FiscalPeriodId,
            payment.FiscalPeriod?.Label ?? string.Empty,
            payment.FiscalPeriod?.IsOpen ?? false,
            payment.BankAccountId,
            payment.BankAccount?.AccountName ?? string.Empty,
            payment.Amount,
            payment.Status,
            payment.JournalId,
            journalNumber,
            payment.Reference,
            payment.Notes,
            payment.RejectionReason,
            payment.VoidReason,
            ResolveName(names, payment.CreatedBy),
            payment.CreatedAtUtc,
            ResolveName(names, payment.SubmittedBy),
            payment.SubmittedAtUtc,
            ResolveName(names, payment.ApprovedBy),
            payment.ApprovedAtUtc,
            ResolveName(names, payment.PostedBy),
            payment.PostedAtUtc,
            payment.RowVersion is null ? string.Empty : Convert.ToBase64String(payment.RowVersion),
            allocations);
    }

    private static string? ResolveName(Dictionary<string, string> names, string? userId)
    {
        if (string.IsNullOrWhiteSpace(userId))
        {
            return null;
        }

        return names.TryGetValue(userId, out var name) ? name : userId;
    }
}
