using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Banking.Dtos;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Posting;
using FinOps.Domain.Banking;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Banking;

/// <summary>
/// Bank account master data (FR-BNK-001). A balance is read from the ledger account the bank
/// account posts through, so the bank screen and the general ledger can never disagree.
/// </summary>
internal sealed class BankAccountService : IBankAccountService
{
    private const int LookupResultLimit = 20;

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;
    private readonly IPartyLookupService _partyLookup;
    private readonly IDateTimeProvider _dateTimeProvider;

    public BankAccountService(
        IAppDbContext dbContext,
        IUnitOfWork unitOfWork,
        ICompanyService companyService,
        IPartyLookupService partyLookup,
        IDateTimeProvider dateTimeProvider)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
        _partyLookup = partyLookup;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<PagedResult<BankAccountListItemDto>> ListAsync(
        BankAccountListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.BankAccounts
            .AsNoTracking()
            .WhereIfHasText(
                query.Search,
                search => account => account.AccountName.Contains(search)
                    || account.BankName.Contains(search)
                    || account.AccountNumber.Contains(search))
            .WhereIf(query.IsActive.HasValue, account => account.IsActive == query.IsActive!.Value);

        return await filtered
            .OrderBy(account => account.AccountName)
            .Select(account => new BankAccountListItemDto(
                account.Id,
                account.AccountName,
                account.AccountNumber,
                account.BankName,
                account.LedgerAccount!.AccountCode,
                account.IsActive,
                _dbContext.JournalLines
                    .Where(line => line.AccountId == account.LedgerAccountId
                        && line.Journal != null
                        && line.Journal.Status == JournalStatus.Posted)
                    .Sum(line => line.Debit - line.Credit)))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<BankAccountDto> GetAsync(int bankAccountId, CancellationToken cancellationToken)
    {
        var filtered = _dbContext.BankAccounts
            .AsNoTracking()
            .Where(account => account.Id == bankAccountId);

        var bankAccount = await Project(filtered).FirstOrDefaultAsync(cancellationToken);

        return Guard.AgainstMissingEntity(bankAccount, "Bank account", bankAccountId);
    }

    public async Task<BankAccountDto> CreateAsync(
        SaveBankAccountRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var companyId = await _companyService.GetCompanyIdAsync(cancellationToken);
        await _partyLookup.EnsureAccountsUsableAsync(new[] { request.LedgerAccountId }, cancellationToken);
        await EnsureAccountNumberIsFreeAsync(companyId, request.AccountNumber, excludedId: null, cancellationToken);

        var bankAccount = new BankAccount(
            companyId,
            request.AccountName,
            request.AccountNumber,
            request.BankName,
            request.LedgerAccountId);

        await _unitOfWork.Repository<BankAccount>().AddAsync(bankAccount, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(bankAccount.Id, cancellationToken);
    }

    public async Task<BankAccountDto> UpdateAsync(
        int bankAccountId,
        SaveBankAccountRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var bankAccount = await _unitOfWork.Repository<BankAccount>()
            .GetRequiredAsync(bankAccountId, cancellationToken);

        await EnsureAccountNumberIsFreeAsync(
            bankAccount.CompanyId,
            request.AccountNumber,
            bankAccountId,
            cancellationToken);

        bankAccount.Update(request.AccountName, request.AccountNumber, request.BankName);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(bankAccount.Id, cancellationToken);
    }

    public async Task<BankAccountDto> SetActiveAsync(
        int bankAccountId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var bankAccount = await _unitOfWork.Repository<BankAccount>()
            .GetRequiredAsync(bankAccountId, cancellationToken);

        if (isActive)
        {
            bankAccount.Activate();
        }
        else
        {
            await EnsureNoPostedActivityAsync(bankAccount, cancellationToken);
            bankAccount.Deactivate();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(bankAccount.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<LookupItem>> LookupAsync(string? search, CancellationToken cancellationToken)
    {
        return await _dbContext.BankAccounts
            .AsNoTracking()
            .Where(account => account.IsActive)
            .WhereIfHasText(
                search,
                text => account => account.AccountName.Contains(text) || account.BankName.Contains(text))
            .OrderBy(account => account.AccountName)
            .Take(LookupResultLimit)
            .Select(account => new LookupItem(account.Id, account.AccountNumber, account.AccountName))
            .ToListAsync(cancellationToken);
    }

    public async Task<BankBalanceDto> GetBalanceAsync(int bankAccountId, CancellationToken cancellationToken)
    {
        var bankAccount = await _dbContext.BankAccounts
            .AsNoTracking()
            .Where(account => account.Id == bankAccountId)
            .Select(account => new { account.Id, account.AccountName, account.LedgerAccountId })
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = Guard.AgainstMissingEntity(bankAccount, "Bank account", bankAccountId);

        var balance = await _dbContext.JournalLines
            .AsNoTracking()
            .Where(line => line.AccountId == resolved.LedgerAccountId
                && line.Journal != null
                && line.Journal.Status == JournalStatus.Posted)
            .SumAsync(line => (decimal?)(line.Debit - line.Credit), cancellationToken);

        return new BankBalanceDto(
            resolved.Id,
            resolved.AccountName,
            balance ?? 0m,
            _dateTimeProvider.Today);
    }

    private static IQueryable<BankAccountDto> Project(IQueryable<BankAccount> source)
    {
        return source.Select(account => new BankAccountDto(
            account.Id,
            account.AccountName,
            account.AccountNumber,
            account.BankName,
            account.LedgerAccountId,
            account.LedgerAccount!.AccountCode,
            account.LedgerAccount!.Name,
            account.IsActive));
    }

    private async Task EnsureAccountNumberIsFreeAsync(
        int companyId,
        string accountNumber,
        int? excludedId,
        CancellationToken cancellationToken)
    {
        var normalized = Guard.AgainstNullOrWhiteSpace(accountNumber);

        var isTaken = await _dbContext.BankAccounts
            .AsNoTracking()
            .AnyAsync(
                account => account.CompanyId == companyId
                    && account.AccountNumber == normalized
                    && (excludedId == null || account.Id != excludedId),
                cancellationToken);

        Guard.AgainstConflict(isTaken, ErrorMessages.For(ErrorMessages.AccountCodeInUse, normalized));
    }

    private async Task EnsureNoPostedActivityAsync(
        BankAccount bankAccount,
        CancellationToken cancellationToken)
    {
        var hasActivity = await _dbContext.BankTransactions
            .AsNoTracking()
            .AnyAsync(
                transaction => transaction.BankAccountId == bankAccount.Id
                    && transaction.Status == PostingStatus.Posted,
                cancellationToken);

        Guard.AgainstConflict(
            hasActivity,
            ErrorMessages.For(ErrorMessages.BankAccountHasActivity, bankAccount.AccountName));
    }
}
