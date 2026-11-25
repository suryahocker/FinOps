using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Accounting;
using FinOps.Domain.Organization;
using FinOps.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace FinOps.Infrastructure.Persistence.Seed;

/// <summary>
/// Brings a new database to a usable state: the four roles, an administrator, the company, the
/// current fiscal year with its twelve periods, and a starter chart of accounts. Every step is
/// idempotent, so it is safe to run on every start.
/// </summary>
public sealed class DbSeeder
{
    private readonly FinOpsDbContext _dbContext;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;
    private readonly IDateTimeProvider _dateTimeProvider;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DbSeeder> _logger;

    public DbSeeder(
        FinOpsDbContext dbContext,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IDateTimeProvider dateTimeProvider,
        IConfiguration configuration,
        ILogger<DbSeeder> logger)
    {
        _dbContext = dbContext;
        _userManager = userManager;
        _roleManager = roleManager;
        _dateTimeProvider = dateTimeProvider;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await EnsureRolesAsync();
        await EnsureAdministratorAsync();

        var company = await EnsureCompanyAsync(cancellationToken);
        await EnsureCurrentFiscalYearAsync(company, cancellationToken);
        await EnsureStarterAccountsAsync(company, cancellationToken);
    }

    private async Task EnsureRolesAsync()
    {
        foreach (var roleName in ApplicationRoles.AllRoles)
        {
            if (!await _roleManager.RoleExistsAsync(roleName))
            {
                await _roleManager.CreateAsync(new IdentityRole(roleName));
                _logger.LogInformation("Created role {RoleName}.", roleName);
            }
        }
    }

    private async Task EnsureAdministratorAsync()
    {
        var email = _configuration["Seed:AdminEmail"] ?? "admin@finops.local";
        var password = _configuration["Seed:AdminPassword"] ?? "Admin#12345";
        var fullName = _configuration["Seed:AdminFullName"] ?? "System Administrator";

        if (await _userManager.FindByEmailAsync(email) is not null)
        {
            return;
        }

        var administrator = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = fullName,
            IsActive = true,
            EmailConfirmed = true
        };

        var creation = await _userManager.CreateAsync(administrator, password);
        if (!creation.Succeeded)
        {
            _logger.LogError(
                "Could not create the seed administrator: {Errors}",
                string.Join("; ", creation.Errors.Select(error => error.Description)));

            return;
        }

        // The seed administrator also holds Controller so a fresh database can be driven
        // end to end; create a separate Accountant to exercise maker-checker.
        await _userManager.AddToRolesAsync(administrator, new[] { ApplicationRoles.Admin, ApplicationRoles.Controller });
        _logger.LogInformation("Created the seed administrator {Email}.", email);
    }

    private async Task<Company> EnsureCompanyAsync(CancellationToken cancellationToken)
    {
        var existing = await _dbContext.Companies.FirstOrDefaultAsync(cancellationToken);
        if (existing is not null)
        {
            return existing;
        }

        var name = _configuration["Seed:CompanyName"] ?? "Contoso Holdings Inc.";
        var company = new Company(name, name, "USD", fiscalYearStartMonth: 1);

        await _dbContext.Companies.AddAsync(company, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created the company profile {CompanyName}.", name);

        return company;
    }

    private async Task EnsureCurrentFiscalYearAsync(Company company, CancellationToken cancellationToken)
    {
        var year = _dateTimeProvider.Today.Year;
        var exists = await _dbContext.FiscalYears
            .AnyAsync(candidate => candidate.CompanyId == company.Id && candidate.Year == year, cancellationToken);

        if (exists)
        {
            return;
        }

        var fiscalYear = FiscalYear.CreateWithMonthlyPeriods(company.Id, year, company.FiscalYearStartMonth);

        await _dbContext.FiscalYears.AddAsync(fiscalYear, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created fiscal year {Year} with twelve periods.", year);
    }

    private async Task EnsureStarterAccountsAsync(Company company, CancellationToken cancellationToken)
    {
        if (await _dbContext.ChartOfAccounts.AnyAsync(cancellationToken))
        {
            return;
        }

        var starterAccounts = new (string Code, string Name, AccountType Type)[]
        {
            ("1010", "Operating Bank Account", AccountType.Asset),
            ("1200", "Accounts Receivable", AccountType.Asset),
            ("1400", "Prepaid Expenses", AccountType.Asset),
            ("2000", "Accounts Payable", AccountType.Liability),
            ("2100", "Accrued Liabilities", AccountType.Liability),
            ("3000", "Share Capital", AccountType.Equity),
            ("3100", "Retained Earnings", AccountType.Equity),
            ("4000", "Service Revenue", AccountType.Revenue),
            ("4100", "Subscription Revenue", AccountType.Revenue),
            ("5000", "Payroll and Benefits", AccountType.Expense),
            ("6120", "Cloud Hosting Expense", AccountType.Expense),
            ("6300", "Rent Expense", AccountType.Expense),
            ("6450", "Travel and Entertainment", AccountType.Expense),
            ("6500", "Professional Fees", AccountType.Expense)
        };

        var accounts = starterAccounts
            .Select(account => new ChartOfAccount(company.Id, account.Code, account.Name, account.Type, null))
            .ToList();

        await _dbContext.ChartOfAccounts.AddRangeAsync(accounts, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Created {Count} starter accounts.", accounts.Count);
    }
}
