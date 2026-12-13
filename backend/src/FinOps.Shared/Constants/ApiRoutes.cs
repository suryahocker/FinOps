namespace FinOps.Shared.Constants;

/// <summary>
/// Central route table. Controllers reference these constants so a route is never spelled twice.
/// </summary>
public static class ApiRoutes
{
    public const string Base = "api/v1";

    public static class Auth
    {
        public const string Controller = Base + "/auth";
        public const string Login = "login";
        public const string Logout = "logout";
        public const string Me = "me";
        public const string ChangePassword = "change-password";
    }

    public static class Users
    {
        public const string Controller = Base + "/users";
        public const string ById = "{id}";
        public const string Activate = "{id}/activate";
        public const string Deactivate = "{id}/deactivate";
        public const string Roles = "{id}/roles";
        public const string ResetPassword = "{id}/reset-password";
        public const string RoleList = Base + "/roles";
    }

    public static class Company
    {
        public const string Controller = Base + "/company";
    }

    public static class Fiscal
    {
        public const string YearsController = Base + "/fiscal-years";
        public const string YearById = "{id}";
        public const string PeriodsOfYear = "{id}/periods";
        public const string PeriodsController = Base + "/periods";
        public const string Current = "current";
        public const string Close = "{id}/close";
        public const string Reopen = "{id}/reopen";
    }

    public static class Accounts
    {
        public const string Controller = Base + "/accounts";
        public const string ById = "{id}";
        public const string Activate = "{id}/activate";
        public const string Deactivate = "{id}/deactivate";
        public const string Lookup = "lookup";
    }

    public static class Journals
    {
        public const string Controller = Base + "/journals";
        public const string ById = "{id}";
        public const string Submit = "{id}/submit";
        public const string Approve = "{id}/approve";
        public const string Reject = "{id}/reject";
        public const string Post = "{id}/post";
        public const string Reverse = "{id}/reverse";
        public const string Audit = "{id}/audit";
    }

    public static class Approvals
    {
        public const string Controller = Base + "/approvals";
        public const string Pending = "pending";
        public const string Count = "count";
    }

    public static class GeneralLedger
    {
        public const string Controller = Base + "/general-ledger";
        public const string Transactions = "transactions";
    }

    public static class Reports
    {
        public const string Controller = Base + "/reports";
        public const string TrialBalance = "trial-balance";
        public const string GeneralLedger = "general-ledger";
        public const string ProfitAndLoss = "profit-and-loss";
    }

    public static class Dashboard
    {
        public const string Controller = Base + "/dashboard";
        public const string Summary = "summary";
    }

    public static class AuditLogs
    {
        public const string Controller = Base + "/audit-logs";
    }

    public static class Customers
    {
        public const string Controller = Base + "/customers";
        public const string ById = "{id}";
        public const string Activate = "{id}/activate";
        public const string Deactivate = "{id}/deactivate";
        public const string Lookup = "lookup";
        public const string OpenInvoices = "{id}/open-invoices";
        public const string Balance = "{id}/balance";
    }

    public static class Invoices
    {
        public const string Controller = Base + "/invoices";
        public const string ById = "{id}";
        public const string Issue = "{id}/issue";
        public const string Void = "{id}/void";
        public const string Allocations = "{id}/allocations";
    }

    public static class Receipts
    {
        public const string Controller = Base + "/receipts";
        public const string ById = "{id}";
        public const string Allocations = "{id}/allocations";
        public const string AllocationById = "{id}/allocations/{allocationId}";
        public const string Void = "{id}/void";
    }

    public static class Vendors
    {
        public const string Controller = Base + "/vendors";
        public const string ById = "{id}";
        public const string Activate = "{id}/activate";
        public const string Deactivate = "{id}/deactivate";
        public const string Lookup = "lookup";
        public const string OpenBills = "{id}/open-bills";
        public const string Balance = "{id}/balance";
    }

    public static class Bills
    {
        public const string Controller = Base + "/bills";
        public const string ById = "{id}";
        public const string Receive = "{id}/receive";
        public const string Void = "{id}/void";
    }

    public static class Payments
    {
        public const string Controller = Base + "/payments";
        public const string ById = "{id}";
        public const string Submit = "{id}/submit";
        public const string Approve = "{id}/approve";
        public const string Reject = "{id}/reject";
        public const string Post = "{id}/post";
        public const string Void = "{id}/void";
        public const string Pending = "pending";
    }

    public static class BankAccounts
    {
        public const string Controller = Base + "/bank-accounts";
        public const string ById = "{id}";
        public const string Activate = "{id}/activate";
        public const string Deactivate = "{id}/deactivate";
        public const string Lookup = "lookup";
        public const string Balance = "{id}/balance";
    }

    public static class BankTransactions
    {
        public const string Controller = Base + "/bank-transactions";
        public const string ById = "{id}";
        public const string Transfer = "transfer";
        public const string Void = "{id}/void";
    }

    public static class Aging
    {
        public const string ReceivablesController = Base + "/reports/ar-aging";
        public const string PayablesController = Base + "/reports/ap-aging";
    }

    public const string Health = "health";
}
