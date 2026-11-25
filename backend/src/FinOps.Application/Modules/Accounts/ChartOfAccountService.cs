using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using FinOps.Application.Modules.Accounts.Dtos;
using FinOps.Application.Modules.Company;
using FinOps.Domain.Accounting;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Accounts;

/// <summary>
/// Chart of Accounts maintenance (FR-COA-001). Flat by decision A-5; an account that carries
/// posted activity can never be deactivated.
/// </summary>
internal sealed class ChartOfAccountService : IChartOfAccountService
{
    private const int LookupResultLimit = 20;

    private readonly IAppDbContext _dbContext;
    private readonly IUnitOfWork _unitOfWork;
    private readonly ICompanyService _companyService;

    public ChartOfAccountService(IAppDbContext dbContext, IUnitOfWork unitOfWork, ICompanyService companyService)
    {
        _dbContext = dbContext;
        _unitOfWork = unitOfWork;
        _companyService = companyService;
    }

    public async Task<PagedResult<AccountListItemDto>> ListAsync(
        AccountListQuery query,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var filtered = _dbContext.ChartOfAccounts
            .AsNoTracking()
            .WhereIfHasText(
                query.Search,
                search => account => account.AccountCode.Contains(search) || account.Name.Contains(search))
            .WhereIf(query.AccountType.HasValue, account => account.AccountType == query.AccountType!.Value)
            .WhereIf(query.IsActive.HasValue, account => account.IsActive == query.IsActive!.Value);

        var sorted = SortAccounts(filtered, query);

        return await sorted
            .Select(account => new AccountListItemDto(
                account.Id,
                account.AccountCode,
                account.Name,
                account.AccountType,
                account.NormalBalance,
                account.IsActive))
            .ToPagedResultAsync(query.Page, query.PageSize, cancellationToken);
    }

    public async Task<AccountDto> GetAsync(int accountId, CancellationToken cancellationToken)
    {
        // Filter the entity query first: a predicate over the DTO cannot be translated to SQL.
        var filtered = _dbContext.ChartOfAccounts
            .AsNoTracking()
            .Where(candidate => candidate.Id == accountId);

        var account = await ProjectAccounts(filtered).FirstOrDefaultAsync(cancellationToken);

        return Guard.AgainstMissingEntity(account, "Account", accountId);
    }

    public async Task<AccountDto> CreateAsync(CreateAccountRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var companyId = await _companyService.GetCompanyIdAsync(cancellationToken);
        await EnsureAccountCodeIsFreeAsync(companyId, request.AccountCode, excludedAccountId: null, cancellationToken);

        var account = new ChartOfAccount(
            companyId,
            request.AccountCode,
            request.Name,
            request.AccountType,
            request.Description);

        await _unitOfWork.Repository<ChartOfAccount>().AddAsync(account, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(account.Id, cancellationToken);
    }

    public async Task<AccountDto> UpdateAsync(
        int accountId,
        UpdateAccountRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        var account = await _unitOfWork.Repository<ChartOfAccount>()
            .GetRequiredAsync(accountId, cancellationToken);

        await EnsureAccountCodeIsFreeAsync(account.CompanyId, request.AccountCode, accountId, cancellationToken);

        account.Update(request.AccountCode, request.Name, request.AccountType, request.Description);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return await GetAsync(account.Id, cancellationToken);
    }

    public async Task<AccountDto> SetActiveAsync(
        int accountId,
        bool isActive,
        CancellationToken cancellationToken)
    {
        var account = await _unitOfWork.Repository<ChartOfAccount>()
            .GetRequiredAsync(accountId, cancellationToken);

        if (isActive)
        {
            account.Activate();
        }
        else
        {
            await EnsureAccountHasNoPostedActivityAsync(account, cancellationToken);
            account.Deactivate();
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(account.Id, cancellationToken);
    }

    public async Task<IReadOnlyList<LookupItem>> LookupAsync(
        string? search,
        AccountType? accountType,
        CancellationToken cancellationToken) =>
        await _dbContext.ChartOfAccounts
            .AsNoTracking()
            .Where(account => account.IsActive)
            .WhereIf(accountType.HasValue, account => account.AccountType == accountType!.Value)
            .WhereIfHasText(
                search,
                text => account => account.AccountCode.Contains(text) || account.Name.Contains(text))
            .OrderBy(account => account.AccountCode)
            .Take(LookupResultLimit)
            .Select(account => new LookupItem(account.Id, account.AccountCode, account.Name))
            .ToListAsync(cancellationToken);

    private async Task EnsureAccountCodeIsFreeAsync(
        int companyId,
        string accountCode,
        int? excludedAccountId,
        CancellationToken cancellationToken)
    {
        var normalizedCode = Guard.AgainstNullOrWhiteSpace(accountCode);

        var isTaken = await _dbContext.ChartOfAccounts
            .AsNoTracking()
            .AnyAsync(
                account => account.CompanyId == companyId
                    && account.AccountCode == normalizedCode
                    && (excludedAccountId == null || account.Id != excludedAccountId),
                cancellationToken);

        Guard.AgainstConflict(isTaken, ErrorMessages.For(ErrorMessages.AccountCodeInUse, normalizedCode));
    }

    private async Task EnsureAccountHasNoPostedActivityAsync(
        ChartOfAccount account,
        CancellationToken cancellationToken)
    {
        var hasPostedLines = await _dbContext.JournalLines
            .AsNoTracking()
            .AnyAsync(
                line => line.AccountId == account.Id
                    && line.Journal != null
                    && line.Journal.Status == JournalStatus.Posted,
                cancellationToken);

        Guard.AgainstConflict(
            hasPostedLines,
            ErrorMessages.For(ErrorMessages.AccountHasPostedActivity, account.DisplayName));
    }

    private static IQueryable<ChartOfAccount> SortAccounts(IQueryable<ChartOfAccount> source, AccountListQuery query)
    {
        var sortBy = query.SortBy?.Trim().ToLowerInvariant();

        return sortBy switch
        {
            "name" => source.OrderByDirection(account => account.Name, query.SortDescending),
            "type" => source.OrderByDirection(account => account.AccountType, query.SortDescending),
            _ => source.OrderByDirection(account => account.AccountCode, query.SortDescending)
        };
    }

    private static IQueryable<AccountDto> ProjectAccounts(IQueryable<ChartOfAccount> source)
    {
        return source.Select(account => new AccountDto(
            account.Id,
            account.AccountCode,
            account.Name,
            account.AccountType,
            account.NormalBalance,
            account.Description,
            account.ParentAccountId,
            account.IsActive));
    }
}
