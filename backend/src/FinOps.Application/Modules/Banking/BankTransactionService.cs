using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Banking.Dtos;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Documents.Dtos;
using FinOps.Application.Modules.Posting;
using FinOps.Domain.Banking;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Banking;

/// <summary>
/// Cash movements recorded directly against a bank account (FR-BNK-001). Each one posts the
/// moment it is recorded and is corrected by voiding, which reverses its journal (BR-004).
/// </summary>
internal sealed class BankTransactionService : IBankTransactionService
{
    private const string DocumentTypeName = nameof(BankTransaction);

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly ILedgerPostingService _postingService;
    private readonly IFiscalPeriodResolver _periodResolver;
    private readonly IPartyLookupService _partyLookup;
    private readonly IAuditWriter _auditWriter;

    public BankTransactionService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        ILedgerPostingService postingService,
        IFiscalPeriodResolver periodResolver,
        IPartyLookupService partyLookup,
        IAuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _postingService = postingService;
        _periodResolver = periodResolver;
        _partyLookup = partyLookup;
        _auditWriter = auditWriter;
    }

    public async Task<PagedResult<BankTransactionDto>> ListAsync(
        BankTransactionListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.BankTransactions
            .AsNoTracking()
            .WhereIf(query.BankAccountId.HasValue, transaction =>
                transaction.BankAccountId == query.BankAccountId!.Value
                || transaction.CounterBankAccountId == query.BankAccountId!.Value)
            .WhereIf(query.TransactionType.HasValue, transaction =>
                transaction.TransactionType == query.TransactionType!.Value)
            .WhereIf(query.Status.HasValue, transaction => transaction.Status == query.Status!.Value)
            .WhereIf(query.FromDate.HasValue, transaction => transaction.TransactionDate >= query.FromDate!.Value)
            .WhereIf(query.ToDate.HasValue, transaction => transaction.TransactionDate <= query.ToDate!.Value);

        var page = await ProjectRows(filtered
                .OrderByDescending(transaction => transaction.TransactionDate)
                .ThenByDescending(transaction => transaction.Id))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);

        var items = page.Items.Select(ToDto).ToList();

        return new PagedResult<BankTransactionDto>(items, page.Page, page.PageSize, page.TotalCount);
    }

    public async Task<BankTransactionDto> GetAsync(int transactionId, CancellationToken cancellationToken)
    {
        var filtered = _dbContext.BankTransactions
            .AsNoTracking()
            .Where(transaction => transaction.Id == transactionId);

        var row = await ProjectRows(filtered).FirstOrDefaultAsync(cancellationToken);

        return ToDto(Guard.AgainstMissingEntity(row, "Bank transaction", transactionId));
    }

    public Task<BankTransactionDto> RecordMovementAsync(
        RecordBankMovementRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var companyId = await _companyService.GetCompanyIdAsync(token);
                await _partyLookup.EnsureBankAccountUsableAsync(request.BankAccountId, token);
                await _partyLookup.EnsureAccountsUsableAsync(new[] { request.CounterAccountId }, token);

                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.TransactionDate, token);

                var transaction = BankTransaction.CreateMovement(
                    companyId,
                    request.BankAccountId,
                    request.TransactionDate,
                    period.Id,
                    request.TransactionType,
                    request.Amount,
                    request.Description,
                    request.Reference,
                    request.CounterAccountId);

                await _unitOfWork.Repository<BankTransaction>().AddAsync(transaction, token);
                await _unitOfWork.SaveChangesAsync(token);

                var bankLedgerAccountId = await _partyLookup.GetBankLedgerAccountIdAsync(
                    request.BankAccountId,
                    token);

                // A deposit moves cash in and the counter account out; a withdrawal is the
                // reverse. The counter account is always the other side of the same amount.
                var isDeposit = request.TransactionType == BankTransactionType.Deposit;
                var lines = new List<PostingLine>
                {
                    new(
                        bankLedgerAccountId,
                        isDeposit ? transaction.Amount : 0m,
                        isDeposit ? 0m : transaction.Amount,
                        request.Description),
                    new(
                        request.CounterAccountId,
                        isDeposit ? 0m : transaction.Amount,
                        isDeposit ? transaction.Amount : 0m,
                        request.Description)
                };

                await PostAndStampAsync(transaction, period, lines, token);

                return await GetAsync(transaction.Id, token);
            },
            cancellationToken);
    }

    public Task<BankTransactionDto> RecordTransferAsync(
        RecordBankTransferRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                Guard.AgainstBrokenRule(
                    request.FromBankAccountId == request.ToBankAccountId,
                    ErrorMessages.TransferNeedsTwoAccounts);

                var companyId = await _companyService.GetCompanyIdAsync(token);
                await _partyLookup.EnsureBankAccountUsableAsync(request.FromBankAccountId, token);
                await _partyLookup.EnsureBankAccountUsableAsync(request.ToBankAccountId, token);

                var period = await _periodResolver.GetOpenPeriodForDateAsync(request.TransactionDate, token);

                var transaction = BankTransaction.CreateTransfer(
                    companyId,
                    request.FromBankAccountId,
                    request.ToBankAccountId,
                    request.TransactionDate,
                    period.Id,
                    request.Amount,
                    request.Description,
                    request.Reference);

                await _unitOfWork.Repository<BankTransaction>().AddAsync(transaction, token);
                await _unitOfWork.SaveChangesAsync(token);

                var fromLedgerAccountId = await _partyLookup.GetBankLedgerAccountIdAsync(
                    request.FromBankAccountId,
                    token);

                var toLedgerAccountId = await _partyLookup.GetBankLedgerAccountIdAsync(
                    request.ToBankAccountId,
                    token);

                Guard.AgainstBrokenRule(
                    fromLedgerAccountId == toLedgerAccountId,
                    "Both bank accounts post through the same ledger account, so a transfer would have no effect.");

                var lines = new List<PostingLine>
                {
                    new(toLedgerAccountId, transaction.Amount, 0m, request.Description),
                    new(fromLedgerAccountId, 0m, transaction.Amount, request.Description)
                };

                await PostAndStampAsync(transaction, period, lines, token);

                return await GetAsync(transaction.Id, token);
            },
            cancellationToken);
    }

    public Task<BankTransactionDto> VoidAsync(
        int transactionId,
        VoidRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        return _unitOfWork.ExecuteInTransactionAsync(
            async token =>
            {
                var transaction = await LoadForUpdateAsync(transactionId, request.RowVersion, token);

                transaction.Void(request.Reason);

                Guard.AgainstConflict(
                    !transaction.JournalId.HasValue,
                    ErrorMessages.For(ErrorMessages.DocumentNotPosted, transaction.Description));

                await _postingService.ReverseAsync(
                    transaction.JournalId!.Value,
                    request.ReversalDate ?? transaction.TransactionDate,
                    request.Reason,
                    token);

                await _unitOfWork.SaveChangesAsync(token);

                await _auditWriter.WriteAsync(
                    AuditAction.Voided,
                    DocumentTypeName,
                    transaction.Id.ToEntityId(),
                    $"Bank transaction voided. Reason: {request.Reason}",
                    token);

                return await GetAsync(transaction.Id, token);
            },
            cancellationToken);
    }

    private async Task PostAndStampAsync(
        BankTransaction transaction,
        Domain.Organization.FiscalPeriod period,
        IReadOnlyCollection<PostingLine> lines,
        CancellationToken cancellationToken)
    {
        var journal = await _postingService.PostAsync(
            JournalSource.BankTransaction,
            DocumentTypeName,
            transaction.Id,
            transaction.Id.ToEntityId(),
            transaction.TransactionDate,
            period,
            transaction.Description,
            lines,
            cancellationToken);

        transaction.MarkPosted(journal.Id);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.Posted,
            DocumentTypeName,
            transaction.Id.ToEntityId(),
            $"{transaction.TransactionType} of {transaction.Amount:N2} posted as {journal.JournalNumber}.",
            cancellationToken);
    }

    private async Task<BankTransaction> LoadForUpdateAsync(
        int transactionId,
        string? rowVersion,
        CancellationToken cancellationToken)
    {
        var transaction = await _dbContext.BankTransactions
            .FirstOrDefaultAsync(candidate => candidate.Id == transactionId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(transaction, "Bank transaction", transactionId);
        _unitOfWork.Repository<BankTransaction>().SetOriginalRowVersion(resolved, rowVersion);

        return resolved;
    }

    /// <summary>
    /// Reads the flat columns in the database. The row version is converted and the DTO built in
    /// memory, because neither a base64 conversion nor the journal lookup belongs in SQL.
    /// </summary>
    private IQueryable<BankTransactionRow> ProjectRows(IQueryable<BankTransaction> source)
    {
        return source.Select(transaction => new BankTransactionRow(
            transaction.Id,
            transaction.BankAccountId,
            transaction.BankAccount!.AccountName,
            transaction.TransactionDate,
            transaction.TransactionType,
            transaction.Amount,
            transaction.Description,
            transaction.Reference,
            transaction.CounterAccountId,
            transaction.CounterAccount != null ? transaction.CounterAccount.AccountCode : null,
            transaction.CounterAccount != null ? transaction.CounterAccount.Name : null,
            transaction.CounterBankAccountId,
            transaction.CounterBankAccount != null ? transaction.CounterBankAccount.AccountName : null,
            transaction.Status,
            transaction.JournalId,
            _dbContext.Journals
                .Where(journal => journal.Id == transaction.JournalId)
                .Select(journal => journal.JournalNumber)
                .FirstOrDefault(),
            transaction.VoidReason,
            transaction.RowVersion));
    }

    private static BankTransactionDto ToDto(BankTransactionRow row)
    {
        var signedAmount = row.TransactionType == BankTransactionType.Deposit ? row.Amount : -row.Amount;

        return new BankTransactionDto(
            row.Id,
            row.BankAccountId,
            row.BankAccountName,
            row.TransactionDate,
            row.TransactionType,
            row.Amount,
            signedAmount,
            row.Description,
            row.Reference,
            row.CounterAccountId,
            row.CounterAccountCode,
            row.CounterAccountName,
            row.CounterBankAccountId,
            row.CounterBankAccountName,
            row.Status,
            row.JournalId,
            row.JournalNumber,
            row.VoidReason,
            row.RowVersion is null ? string.Empty : Convert.ToBase64String(row.RowVersion));
    }

    private sealed record BankTransactionRow(
        int Id,
        int BankAccountId,
        string BankAccountName,
        DateOnly TransactionDate,
        BankTransactionType TransactionType,
        decimal Amount,
        string Description,
        string? Reference,
        int? CounterAccountId,
        string? CounterAccountCode,
        string? CounterAccountName,
        int? CounterBankAccountId,
        string? CounterBankAccountName,
        PostingStatus Status,
        int? JournalId,
        string? JournalNumber,
        string? VoidReason,
        byte[]? RowVersion);
}
