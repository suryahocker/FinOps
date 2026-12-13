using System.Reflection;
using FinOps.Application.Common.Abstractions;
using FinOps.Application.Modules.Accounts;
using FinOps.Application.Modules.Aging;
using FinOps.Application.Modules.Audit;
using FinOps.Application.Modules.Banking;
using FinOps.Application.Modules.Bills;
using FinOps.Application.Modules.Invoices;
using FinOps.Application.Modules.Parties;
using FinOps.Application.Modules.Payments;
using FinOps.Application.Modules.Posting;
using FinOps.Application.Modules.Receipts;
using FinOps.Application.Modules.Auth;
using FinOps.Application.Modules.Company;
using FinOps.Application.Modules.Dashboard;
using FinOps.Application.Modules.Fiscal;
using FinOps.Application.Modules.Journals;
using FinOps.Application.Modules.Ledger;
using FinOps.Application.Modules.Reports;
using FinOps.Application.Modules.Users;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;

namespace FinOps.Application;

/// <summary>
/// Single registration point for the application layer. Services are scoped because each one
/// participates in the request's unit of work.
/// </summary>
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IUserService, UserService>();
        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IFiscalService, FiscalService>();
        services.AddScoped<IFiscalPeriodResolver, FiscalPeriodResolver>();
        services.AddScoped<IChartOfAccountService, ChartOfAccountService>();
        services.AddScoped<IJournalService, JournalService>();
        services.AddScoped<IGeneralLedgerService, GeneralLedgerService>();
        services.AddScoped<IReportService, ReportService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IAuditLogService, AuditLogService>();

        // Receivables, payables and banking.
        services.AddScoped<ILedgerPostingService, LedgerPostingService>();
        services.AddScoped<IPartyLookupService, PartyLookupService>();
        services.AddScoped<ICustomerService, CustomerService>();
        services.AddScoped<IVendorService, VendorService>();
        services.AddScoped<IInvoiceService, InvoiceService>();
        services.AddScoped<IBillService, BillService>();
        services.AddScoped<IReceiptService, ReceiptService>();
        services.AddScoped<IPaymentService, PaymentService>();
        services.AddScoped<IBankAccountService, BankAccountService>();
        services.AddScoped<IBankTransactionService, BankTransactionService>();
        services.AddScoped<IAgingService, AgingService>();

        // Every validator in this assembly, so adding a validator needs no registration edit.
        services.AddValidatorsFromAssembly(Assembly.GetExecutingAssembly(), ServiceLifetime.Scoped);

        return services;
    }
}
