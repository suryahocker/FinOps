using FinOps.Domain.Accounting;
using FinOps.Domain.Banking;
using FinOps.Domain.Controls;
using FinOps.Domain.Organization;
using FinOps.Domain.Payables;
using FinOps.Domain.Receivables;
using Microsoft.EntityFrameworkCore;

namespace FinOps.Application.Common.Abstractions;

/// <summary>
/// The persistence surface the application layer is allowed to see. Services compose LINQ
/// projections against these sets; nothing in the application layer touches the EF context type.
/// </summary>
public interface IAppDbContext
{
    DbSet<Company> Companies { get; }

    DbSet<FiscalYear> FiscalYears { get; }

    DbSet<FiscalPeriod> FiscalPeriods { get; }

    DbSet<ChartOfAccount> ChartOfAccounts { get; }

    DbSet<Journal> Journals { get; }

    DbSet<JournalLine> JournalLines { get; }

    DbSet<Customer> Customers { get; }

    DbSet<Vendor> Vendors { get; }

    DbSet<BankAccount> BankAccounts { get; }

    DbSet<CustomerInvoice> CustomerInvoices { get; }

    DbSet<CustomerInvoiceLine> CustomerInvoiceLines { get; }

    DbSet<Receipt> Receipts { get; }

    DbSet<ReceiptAllocation> ReceiptAllocations { get; }

    DbSet<VendorBill> VendorBills { get; }

    DbSet<VendorBillLine> VendorBillLines { get; }

    DbSet<Payment> Payments { get; }

    DbSet<PaymentAllocation> PaymentAllocations { get; }

    DbSet<BankTransaction> BankTransactions { get; }

    /// <summary>Read-only projection of the Identity user table, for display-name joins.</summary>
    DbSet<UserReference> UserReferences { get; }

    DbSet<AuditLog> AuditLogs { get; }

    DbSet<NumberSequence> NumberSequences { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
