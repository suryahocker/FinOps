using System.Reflection;
using FinOps.Application.Common.Abstractions;
using FinOps.Domain.Accounting;
using FinOps.Domain.Banking;
using FinOps.Domain.Controls;
using FinOps.Domain.Organization;
using FinOps.Domain.Payables;
using FinOps.Domain.Receivables;
using FinOps.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Infrastructure.Persistence;

/// <summary>
/// The single EF Core context: Identity tables plus the FinOps schema. Monetary precision is set
/// as a model-wide convention so no entity can be configured with the wrong scale (BR-010).
/// </summary>
public sealed class FinOpsDbContext : IdentityDbContext<ApplicationUser, IdentityRole, string>, IAppDbContext
{
    public FinOpsDbContext(DbContextOptions<FinOpsDbContext> options)
        : base(options)
    {
    }

    public DbSet<Company> Companies
    {
        get { return Set<Company>(); }
    }

    public DbSet<FiscalYear> FiscalYears
    {
        get { return Set<FiscalYear>(); }
    }

    public DbSet<FiscalPeriod> FiscalPeriods
    {
        get { return Set<FiscalPeriod>(); }
    }

    public DbSet<ChartOfAccount> ChartOfAccounts
    {
        get { return Set<ChartOfAccount>(); }
    }

    public DbSet<Journal> Journals
    {
        get { return Set<Journal>(); }
    }

    public DbSet<JournalLine> JournalLines
    {
        get { return Set<JournalLine>(); }
    }

    public DbSet<Customer> Customers
    {
        get { return Set<Customer>(); }
    }

    public DbSet<Vendor> Vendors
    {
        get { return Set<Vendor>(); }
    }

    public DbSet<BankAccount> BankAccounts
    {
        get { return Set<BankAccount>(); }
    }

    public DbSet<CustomerInvoice> CustomerInvoices
    {
        get { return Set<CustomerInvoice>(); }
    }

    public DbSet<CustomerInvoiceLine> CustomerInvoiceLines
    {
        get { return Set<CustomerInvoiceLine>(); }
    }

    public DbSet<Receipt> Receipts
    {
        get { return Set<Receipt>(); }
    }

    public DbSet<ReceiptAllocation> ReceiptAllocations
    {
        get { return Set<ReceiptAllocation>(); }
    }

    public DbSet<VendorBill> VendorBills
    {
        get { return Set<VendorBill>(); }
    }

    public DbSet<VendorBillLine> VendorBillLines
    {
        get { return Set<VendorBillLine>(); }
    }

    public DbSet<Payment> Payments
    {
        get { return Set<Payment>(); }
    }

    public DbSet<PaymentAllocation> PaymentAllocations
    {
        get { return Set<PaymentAllocation>(); }
    }

    public DbSet<BankTransaction> BankTransactions
    {
        get { return Set<BankTransaction>(); }
    }

    public DbSet<UserReference> UserReferences
    {
        get { return Set<UserReference>(); }
    }

    public DbSet<AuditLog> AuditLogs
    {
        get { return Set<AuditLog>(); }
    }

    public DbSet<NumberSequence> NumberSequences
    {
        get { return Set<NumberSequence>(); }
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        ArgumentNullException.ThrowIfNull(configurationBuilder);

        base.ConfigureConventions(configurationBuilder);

        configurationBuilder
            .Properties<decimal>()
            .HavePrecision(MoneyPrecision.Precision, MoneyPrecision.Scale);
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(Assembly.GetExecutingAssembly());
    }
}
