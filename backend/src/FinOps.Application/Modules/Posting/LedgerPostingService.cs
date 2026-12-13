using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Company;
using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Posting;

/// <summary>
/// Creates the system journals that sub-ledger documents produce. Callers supply the lines; this
/// service owns the numbering, the aggregate call, the audit event and the reversal path.
/// </summary>
internal sealed class LedgerPostingService : ILedgerPostingService
{
    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly IDocumentNumberService _documentNumberService;
    private readonly IFiscalPeriodResolver _periodResolver;
    private readonly ICurrentUser _currentUser;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IAuditWriter _auditWriter;

    public LedgerPostingService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        IDocumentNumberService documentNumberService,
        IFiscalPeriodResolver periodResolver,
        ICurrentUser currentUser,
        IDateTimeProvider dateTimeProvider,
        IAuditWriter auditWriter)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _documentNumberService = documentNumberService;
        _periodResolver = periodResolver;
        _currentUser = currentUser;
        _dateTimeProvider = dateTimeProvider;
        _auditWriter = auditWriter;
    }

    public async Task<Journal> PostAsync(
        JournalSource source,
        string sourceDocumentType,
        int sourceDocumentId,
        string documentNumber,
        DateOnly postingDate,
        FiscalPeriod period,
        string description,
        IReadOnlyCollection<PostingLine> lines,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(period);
        Guard.AgainstNull(lines);
        Guard.AgainstBrokenRule(lines.Count < 2, ErrorMessages.JournalNeedsTwoLines);

        var companyId = await _companyService.GetCompanyIdAsync(cancellationToken);
        var journalNumber = await _documentNumberService.NextAsync(
            DocumentNumberType.Journal,
            postingDate.Year,
            cancellationToken);

        var journal = Journal.CreateSystemJournal(
            companyId,
            journalNumber,
            postingDate,
            period.Id,
            description,
            source,
            sourceDocumentType,
            sourceDocumentId);

        foreach (var line in lines)
        {
            journal.AddSystemLine(line.AccountId, line.Debit, line.Credit, line.Description);
        }

        // A system journal carries its parent document's authorisation, so it posts straight
        // from draft; the aggregate still applies the balance and closed-period rules.
        journal.Post(_currentUser.RequireUserId(), _dateTimeProvider.UtcNow, period);

        await _unitOfWork.Repository<Journal>().AddAsync(journal, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.Posted,
            nameof(Journal),
            journal.Id.ToEntityId(),
            $"{journal.JournalNumber} posted from {sourceDocumentType} {documentNumber}.",
            cancellationToken);

        return journal;
    }

    public async Task<Journal> ReverseAsync(
        int journalId,
        DateOnly reversalDate,
        string reason,
        CancellationToken cancellationToken)
    {
        var original = await _dbContext.Journals
            .Include(journal => journal.Lines)
            .FirstOrDefaultAsync(journal => journal.Id == journalId, cancellationToken);

        var resolved = Guard.AgainstMissingEntity(original, nameof(Journal), journalId);
        var reversalPeriod = await _periodResolver.GetOpenPeriodForDateAsync(reversalDate, cancellationToken);

        var reversalNumber = await _documentNumberService.NextAsync(
            DocumentNumberType.Journal,
            reversalDate.Year,
            cancellationToken);

        var reversal = resolved.CreateReversal(
            reversalNumber,
            reversalDate,
            reversalPeriod,
            reason,
            _currentUser.RequireUserId(),
            _dateTimeProvider.UtcNow);

        await _unitOfWork.Repository<Journal>().AddAsync(reversal, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        // The link closes only once the reversal has an identity.
        resolved.LinkReversal(reversal.Id);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await _auditWriter.WriteAsync(
            AuditAction.Reversed,
            nameof(Journal),
            resolved.Id.ToEntityId(),
            $"{resolved.JournalNumber} reversed by {reversal.JournalNumber}. Reason: {reason}",
            cancellationToken);

        return reversal;
    }

    public async Task<int> GetControlAccountIdAsync(string accountCode, CancellationToken cancellationToken)
    {
        var normalizedCode = Guard.AgainstNullOrWhiteSpace(accountCode);

        var account = await _dbContext.ChartOfAccounts
            .AsNoTracking()
            .Where(candidate => candidate.AccountCode == normalizedCode)
            .Select(candidate => new { candidate.Id, candidate.IsActive, candidate.AccountCode, candidate.Name })
            .FirstOrDefaultAsync(cancellationToken);

        if (account is null)
        {
            throw new BusinessRuleException(
                ErrorMessages.For(ErrorMessages.ControlAccountMissing, normalizedCode));
        }

        Guard.AgainstBrokenRule(
            !account.IsActive,
            ErrorMessages.For(ErrorMessages.AccountInactive, $"{account.AccountCode} - {account.Name}"));

        return account.Id;
    }
}
