using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Journals.Dtos;
using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Journals;

/// <summary>
/// Journal lifecycle orchestration (FR-JRN-001 to FR-JRN-005). The rules themselves live in the
/// Journal aggregate; this service resolves periods and numbers, enforces that referenced
/// accounts are usable, writes audit events and keeps every multi-step operation in one
/// transaction (BR-011).
/// </summary>
internal sealed class JournalService : IJournalService
{
    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly IFiscalPeriodResolver _periodResolver;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditWriter _auditWriter;

    public JournalService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        IFiscalPeriodResolver periodResolver,
        IDocumentNumberService documentNumberService,
        ICurrentUser currentUser,
        IDateTimeProvider dateTimeProvider,
        IAuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _periodResolver = periodResolver;
        _documentNumberService = documentNumberService;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
        _auditWriter = auditWriter;
    }

    public async Task<PagedResult<JournalListItemDto>> ListAsync(
        JournalListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.Journals
            .AsNoTracking()
            .WhereIf(query.Status.HasValue, journal => journal.Status == query.Status!.Value)
            .WhereIf(query.FromDate.HasValue, journal => journal.JournalDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, journal => journal.JournalDate <= query.ToDate!.Value)
            .WhereIf(query.MinAmount.HasValue, journal => journal.TotalDebit >= query.MinAmount!.Value)
            .WhereIf(query.MaxAmount.HasValue, journal => journal.TotalDebit <= query.MaxAmount!.Value)
            .WhereIfHasText(query.CreatedBy, userId => journal => journal.CreatedBy == userId)
            .WhereIfHasText(
                query.Reference,
                text => journal => journal.JournalNumber.Contains(text)
                    || (journal.Reference != null && journal.Reference.Contains(text))
                    || journal.Description.Contains(text));

        var sorted = SortJournals(filtered, query);

        return await sorted
            .Select(journal => new JournalListItemDto(
                journal.Id,
                journal.JournalNumber,
                journal.JournalDate,
                journal.Description,
                journal.Reference,
                journal.Status,
                journal.Source,
                journal.TotalDebit,
                _dbContext.UserReferences
                    .Where(user => user.Id == journal.CreatedBy)
                    .Select(user => user.FullName)
                    .FirstOrDefault(),
                journal.ReversedByJournalId != null))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<JournalDetailDto> GetAsync(int journalId, CancellationToken cancellationToken)
    {
        var journal = await _dbContext.Journals
            .AsNoTracking()
            .Include(entity => entity.Lines)
            .ThenInclude(line => line.Account)
            .Include(entity => entity.FiscalPeriod)
            .FirstOrDefaultAsync(entity => entity.Id == journalId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(journal, "Journal", journalId);
        return await MapDetailAsync(resolved, cancellationToken);
    }

    public Task<JournalDetailDto> CreateDraftAsync(
        SaveJournalRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var companyId = await _companyService.GetCompanyIdAsync(token);
                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.JournalDate, token);
                await EnsureLinesReferenceUsableAccountsAsync(request.Lines, token);

                var journalNumber = await _documentNumberService.NextAsync(
                    DocumentNumberType.Journal,
                    request.JournalDate.Year,
                    token);

                var journal = Journal.CreateDraft(
                    companyId,
                    journalNumber,
                    request.JournalDate,
                    period.Id,
                    request.Description,
                    request.Reference);

                journal.ReplaceLines(ToLineTuples(request.Lines));

                await _unitOfWork.Repository<Journal>().AddAsync(journal, token);
                await _unitOfWork.SaveChangesAsync(token);

                return await GetAsync(journal.Id, token);
            },
            cancellationToken);
    }

    public Task<JournalDetailDto> UpdateDraftAsync(
        int journalId,
        SaveJournalRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var journal = await LoadForUpdateAsync(journalId, request.RowVersion, token);
                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.JournalDate, token);
                await EnsureLinesReferenceUsableAccountsAsync(request.Lines, token);

                journal.UpdateHeader(request.JournalDate, period.Id, request.Description, request.Reference);
                journal.ReplaceLines(ToLineTuples(request.Lines));

                await _unitOfWork.SaveChangesAsync(token);
                return await GetAsync(journal.Id, token);
            },
            cancellationToken);
    }

    public async Task DeleteDraftAsync(int journalId, string? rowVersion, CancellationToken cancellationToken)
    {
        var journal = await LoadForUpdateAsync(journalId, rowVersion, cancellationToken);
        journal.EnsureEditable();

        _unitOfWork.Repository<Journal>().Remove(journal);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<JournalDetailDto> SubmitAsync(
        int journalId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var journal = await LoadForUpdateAsync(journalId, rowVersion, cancellationToken);

        journal.Submit(_currentUser.RequireUserId(), _dateTimeProvider.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await WriteJournalAuditAsync(journal, AuditAction.Submitted, "Submitted for approval.", cancellationToken);

        return await GetAsync(journal.Id, cancellationToken);
    }

    public async Task<JournalDetailDto> ApproveAsync(
        int journalId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var journal = await LoadForUpdateAsync(journalId, rowVersion, cancellationToken);
        var userId = _currentUser.RequireUserId();

        try
        {
            journal.Approve(userId, _dateTimeProvider.UtcNow);
        }
        catch (SelfApprovalNotAllowed)
        {
            // BRD section 15.3 asks for the blocked attempt itself to be recorded.
            await WriteJournalAuditAsync(
                journal,
                AuditAction.SelfApprovalBlocked,
                "A self-approval attempt was refused.",
                cancellationToken);

            throw;
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await WriteJournalAuditAsync(journal, AuditAction.Approved, "Approved.", cancellationToken);

        return await GetAsync(journal.Id, cancellationToken);
    }

    public async Task<JournalDetailDto> RejectAsync(
        int journalId,
        RejectJournalRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var journal = await LoadForUpdateAsync(journalId, request.RowVersion, cancellationToken);

        journal.Reject(_currentUser.RequireUserId(), request.Reason, _dateTimeProvider.UtcNow);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
        await WriteJournalAuditAsync(
            journal,
            AuditAction.Rejected,
            $"Rejected and returned to draft. Reason: {request.Reason}",
            cancellationToken);

        return await GetAsync(journal.Id, cancellationToken);
    }

    public Task<JournalDetailDto> PostAsync(
        int journalId,
        string? rowVersion,
        CancellationToken cancellationToken) =>
        _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var journal = await LoadForUpdateAsync(journalId, rowVersion, token);
                var period = await LoadPeriodAsync(journal.FiscalPeriodId, token);

                journal.Post(_currentUser.RequireUserId(), _dateTimeProvider.UtcNow, period);

                await _unitOfWork.SaveChangesAsync(token);
                await WriteJournalAuditAsync(journal, AuditAction.Posted, "Posted to the general ledger.", token);

                return await GetAsync(journal.Id, token);
            },
            cancellationToken);

    public Task<JournalDetailDto> ReverseAsync(
        int journalId,
        ReverseJournalRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var original = await LoadForUpdateAsync(journalId, request.RowVersion, token);
                var reversalPeriod = await _periodResolver.GetOpenPeriodForDateAsync(request.ReversalDate, token);

                var reversalNumber = await _documentNumberService.NextAsync(
                    DocumentNumberType.Journal,
                    request.ReversalDate.Year,
                    token);

                var reversal = original.CreateReversal(
                    reversalNumber,
                    request.ReversalDate,
                    reversalPeriod,
                    request.Reason,
                    _currentUser.RequireUserId(),
                    _dateTimeProvider.UtcNow);

                await _unitOfWork.Repository<Journal>().AddAsync(reversal, token);
                await _unitOfWork.SaveChangesAsync(token);

                // The link closes only once the reversal has an identity.
                original.LinkReversal(reversal.Id);
                await _unitOfWork.SaveChangesAsync(token);

                await WriteJournalAuditAsync(
                    original,
                    AuditAction.Reversed,
                    $"Reversed by {reversal.JournalNumber}. Reason: {request.Reason}",
                    token);

                return await GetAsync(reversal.Id, token);
            },
            cancellationToken);
    }

    public async Task<IReadOnlyList<PendingApprovalDto>> ListPendingApprovalsAsync(
        CancellationToken cancellationToken) =>
        await BuildPendingApprovalQuery()
            .OrderBy(journal => journal.SubmittedAtUtc)
            .Select(journal => new PendingApprovalDto(
                journal.Id,
                journal.JournalNumber,
                journal.Description,
                _dbContext.UserReferences
                    .Where(user => user.Id == journal.SubmittedBy)
                    .Select(user => user.FullName)
                    .FirstOrDefault(),
                journal.SubmittedAtUtc,
                journal.TotalDebit))
            .ToListAsync(cancellationToken);

    public Task<int> CountPendingApprovalsAsync(CancellationToken cancellationToken)
    {
        return BuildPendingApprovalQuery().CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<JournalAuditEntryDto>> GetAuditTrailAsync(
        int journalId,
        CancellationToken cancellationToken)
    {
        var journalKey = journalId.ToEntityId();

        return await _dbContext.AuditLogs
            .AsNoTracking()
            .Where(entry => entry.EntityType == nameof(Journal) && entry.EntityId == journalKey)
            .OrderByDescending(entry => entry.TimestampUtc)
            .Select(entry => new JournalAuditEntryDto(
                entry.Id,
                entry.Action,
                entry.UserName,
                entry.TimestampUtc,
                entry.NewValues))
            .ToListAsync(cancellationToken);
    }

    /// <summary>
    /// Submitted journals the signed-in user is allowed to act on: never their own creation or
    /// submission, so the queue cannot offer an item the server would refuse (BR-003).
    /// </summary>
    private IQueryable<Journal> BuildPendingApprovalQuery()
    {
        var userId = _currentUser.UserId;

        return _dbContext.Journals
            .AsNoTracking()
            .Where(journal => journal.Status == JournalStatus.Submitted)
            .Where(journal => journal.CreatedBy != userId && journal.SubmittedBy != userId);
    }

    private async Task<Journal> LoadForUpdateAsync(
        int journalId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var journal = await _dbContext.Journals
            .Include(entity => entity.Lines)
            .FirstOrDefaultAsync(entity => entity.Id == journalId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(journal, "Journal", journalId);
        _unitOfWork.Repository<Journal>().SetOriginalRowVersion(resolved, rowVersion);

        return resolved;
    }

    private async Task<FiscalPeriod> LoadPeriodAsync(int fiscalPeriodId, CancellationToken cancellationToken)
    {
        var period = await _dbContext.FiscalPeriods
            .FirstOrDefaultAsync(entity => entity.Id == fiscalPeriodId, cancellationToken);

        return Guard.AgainstMissingEntity(period, "Accounting period", fiscalPeriodId);
    }

    /// <summary>
    /// Loads every referenced account in one query and rejects unknown or inactive accounts,
    /// instead of querying per line.
    /// </summary>
    private async Task EnsureLinesReferenceUsableAccountsAsync(
        IEnumerable<SaveJournalLineRequest> lines,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lines);

        var accountIds = lines.Select(line => line.AccountId).Distinct().ToList();
        Guard.AgainstBrokenRule(accountIds.Count == 0, ErrorMessages.JournalNeedsTwoLines);

        var accounts = await _dbContext.ChartOfAccounts
            .AsNoTracking()
            .Where(account => accountIds.Contains(account.Id))
            .Select(account => new { account.Id, account.AccountCode, account.Name, account.IsActive })
            .ToListAsync(cancellationToken);

        var missingId = accountIds.Except(accounts.Select(account => account.Id)).FirstOrDefault();
        if (missingId != 0)
        {
            throw new NotFoundException("Account", missingId);
        }

        var inactive = accounts.FirstOrDefault(account => !account.IsActive);
        Guard.AgainstBrokenRule(
            inactive is not null,
            ErrorMessages.For(
                ErrorMessages.AccountInactive,
                inactive is null ? string.Empty : $"{inactive.AccountCode} - {inactive.Name}"));
    }

    private Task WriteJournalAuditAsync(
        Journal journal,
        string action,
        string details,
        CancellationToken cancellationToken) =>
        _auditWriter.WriteAsync(
            action,
            nameof(Journal),
            journal.Id.ToEntityId(),
            $"{journal.JournalNumber}: {details}",
            cancellationToken);

    private static IEnumerable<(int AccountId, decimal Debit, decimal Credit, string? Description)> ToLineTuples(
        IEnumerable<SaveJournalLineRequest> lines) =>
        lines.Select(line => (line.AccountId, line.Debit, line.Credit, line.Description));

    private static IQueryable<Journal> SortJournals(IQueryable<Journal> source, JournalListQuery query)
    {
        var sortBy = query.SortBy?.Trim().ToLowerInvariant();

        return sortBy switch
        {
            "number" => source.OrderByDirection(journal => journal.JournalNumber, query.SortDescending),
            "amount" => source.OrderByDirection(journal => journal.TotalDebit, query.SortDescending),
            "status" => source.OrderByDirection(journal => journal.Status, query.SortDescending),
            _ => source
                .OrderByDescending(journal => journal.JournalDate)
                .ThenByDescending(journal => journal.Id)
        };
    }

    private async Task<JournalDetailDto> MapDetailAsync(Journal journal, CancellationToken cancellationToken)
    {
        var userIds = new[] { journal.CreatedBy, journal.SubmittedBy, journal.ApprovedBy, journal.PostedBy }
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

        var relatedNumbers = await LoadRelatedJournalNumbersAsync(journal, cancellationToken);

        var lines = journal.Lines
            .OrderBy(line => line.LineNumber)
            .Select(line => new JournalLineDto(
                line.Id,
                line.LineNumber,
                line.AccountId,
                line.Account?.AccountCode ?? string.Empty,
                line.Account?.Name ?? string.Empty,
                line.Debit,
                line.Credit,
                line.Description))
            .ToList();

        return new JournalDetailDto(
            journal.Id,
            journal.JournalNumber,
            journal.JournalDate,
            journal.FiscalPeriodId,
            journal.FiscalPeriod?.Label ?? string.Empty,
            journal.FiscalPeriod?.IsOpen ?? false,
            journal.Description,
            journal.Reference,
            journal.Status,
            journal.Source,
            journal.TotalDebit,
            journal.TotalCredit,
            journal.IsBalanced,
            ResolveName(names, journal.CreatedBy),
            journal.CreatedAtUtc,
            ResolveName(names, journal.SubmittedBy),
            journal.SubmittedAtUtc,
            ResolveName(names, journal.ApprovedBy),
            journal.ApprovedAtUtc,
            ResolveName(names, journal.PostedBy),
            journal.PostedAtUtc,
            journal.RejectionReason,
            journal.ReversalReason,
            journal.ReversalOfJournalId,
            relatedNumbers.ReversalOfNumber,
            journal.ReversedByJournalId,
            relatedNumbers.ReversedByNumber,
            EncodeRowVersion(journal.RowVersion),
            lines);
    }

    private async Task<(string? ReversalOfNumber, string? ReversedByNumber)> LoadRelatedJournalNumbersAsync(
        Journal journal,
        CancellationToken cancellationToken)
    {
        var relatedIds = new[] { journal.ReversalOfJournalId, journal.ReversedByJournalId }
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .ToList();

        if (relatedIds.Count == 0)
        {
            return (null, null);
        }

        var numbers = await _dbContext.Journals
            .AsNoTracking()
            .Where(candidate => relatedIds.Contains(candidate.Id))
            .ToDictionaryAsync(candidate => candidate.Id, candidate => candidate.JournalNumber, cancellationToken);

        return (
            journal.ReversalOfJournalId.HasValue && numbers.TryGetValue(journal.ReversalOfJournalId.Value, out var of)
                ? of
                : null,
            journal.ReversedByJournalId.HasValue && numbers.TryGetValue(journal.ReversedByJournalId.Value, out var by)
                ? by
                : null);
    }

    private static string? ResolveName(Dictionary<string, string> names, string? userId)
    {
        return string.IsNullOrWhiteSpace(userId)
            ? null
            : names.TryGetValue(userId, out var name) ? name : userId;
    }

    private static string EncodeRowVersion(byte[]? rowVersion)
    {
        return rowVersion is null ? string.Empty : Convert.ToBase64String(rowVersion);
    }
}
