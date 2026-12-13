using FinOps.Application.Common.Abstractions;
using FinOps.Application.Common.Extensions;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Modules.Posting;

/// <summary>
/// Confirms that the master records a transaction points at are usable, in one query per call.
/// Every receivables, payables and banking service validates through here, so "is this customer
/// active" is answered the same way everywhere.
/// </summary>
public interface IPartyLookupService
{
    Task EnsureCustomerUsableAsync(int customerId, CancellationToken cancellationToken);

    Task EnsureVendorUsableAsync(int vendorId, CancellationToken cancellationToken);

    Task EnsureBankAccountUsableAsync(int bankAccountId, CancellationToken cancellationToken);

    /// <summary>Resolves the ledger account a bank account posts through.</summary>
    Task<int> GetBankLedgerAccountIdAsync(int bankAccountId, CancellationToken cancellationToken);

    /// <summary>
    /// Confirms every referenced ledger account exists and is active, in a single query rather
    /// than one per line.
    /// </summary>
    Task EnsureAccountsUsableAsync(IReadOnlyCollection<int> accountIds, CancellationToken cancellationToken);
}

internal sealed class PartyLookupService : IPartyLookupService
{
    private readonly IAppDbContext _dbContext;

    public PartyLookupService(IAppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task EnsureCustomerUsableAsync(int customerId, CancellationToken cancellationToken)
    {
        var customer = await _dbContext.Customers
            .AsNoTracking()
            .Where(candidate => candidate.Id == customerId)
            .Select(candidate => new { candidate.IsActive, candidate.CustomerCode, candidate.Name })
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = Guard.AgainstMissingEntity(customer, "Customer", customerId);

        Guard.AgainstBrokenRule(
            !resolved.IsActive,
            ErrorMessages.For(ErrorMessages.PartyInactive, $"{resolved.CustomerCode} - {resolved.Name}"));
    }

    public async Task EnsureVendorUsableAsync(int vendorId, CancellationToken cancellationToken)
    {
        var vendor = await _dbContext.Vendors
            .AsNoTracking()
            .Where(candidate => candidate.Id == vendorId)
            .Select(candidate => new { candidate.IsActive, candidate.VendorCode, candidate.Name })
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = Guard.AgainstMissingEntity(vendor, "Vendor", vendorId);

        Guard.AgainstBrokenRule(
            !resolved.IsActive,
            ErrorMessages.For(ErrorMessages.PartyInactive, $"{resolved.VendorCode} - {resolved.Name}"));
    }

    public async Task EnsureBankAccountUsableAsync(int bankAccountId, CancellationToken cancellationToken)
    {
        await LoadBankAccountAsync(bankAccountId, cancellationToken);
    }

    public async Task<int> GetBankLedgerAccountIdAsync(int bankAccountId, CancellationToken cancellationToken)
    {
        var bankAccount = await LoadBankAccountAsync(bankAccountId, cancellationToken);

        return bankAccount.LedgerAccountId;
    }

    public async Task EnsureAccountsUsableAsync(
        IReadOnlyCollection<int> accountIds,
        CancellationToken cancellationToken)
    {
        Guard.AgainstNull(accountIds);

        var distinctIds = accountIds.Distinct().ToList();
        Guard.AgainstBrokenRule(distinctIds.Count == 0, "At least one account must be referenced.");

        var accounts = await _dbContext.ChartOfAccounts
            .AsNoTracking()
            .Where(account => distinctIds.Contains(account.Id))
            .Select(account => new { account.Id, account.AccountCode, account.Name, account.IsActive })
            .ToListAsync(cancellationToken);

        var missingId = distinctIds.Except(accounts.Select(account => account.Id)).FirstOrDefault();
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

    private async Task<BankAccountSnapshot> LoadBankAccountAsync(int bankAccountId, CancellationToken cancellationToken)
    {
        var bankAccount = await _dbContext.BankAccounts
            .AsNoTracking()
            .Where(candidate => candidate.Id == bankAccountId)
            .Select(candidate => new BankAccountSnapshot(
                candidate.IsActive,
                candidate.AccountName,
                candidate.LedgerAccountId))
            .FirstOrDefaultAsync(cancellationToken);

        var resolved = Guard.AgainstMissingEntity(bankAccount, "Bank account", bankAccountId);

        Guard.AgainstBrokenRule(
            !resolved.IsActive,
            ErrorMessages.For(ErrorMessages.PartyInactive, resolved.AccountName));

        return resolved;
    }

    private sealed record BankAccountSnapshot(bool IsActive, string AccountName, int LedgerAccountId);
}
