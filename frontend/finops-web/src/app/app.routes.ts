import { Routes } from '@angular/router';

import { authGuard, guestGuard, roleGuard } from '@core/auth/auth.guard';
import { Roles } from '@core/constants/roles';

/**
 * Every feature is lazy loaded, and every authenticated route sits inside the shell. Guards are a
 * navigation convenience; the API authorises each request independently.
 */
export const appRoutes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign in - FinOps',
    loadComponent: () => import('@features/auth/login.component').then((m) => m.LoginComponent),
  },
  {
    path: '',
    canActivate: [authGuard],
    loadComponent: () => import('./layout/shell.component').then((m) => m.ShellComponent),
    children: [
      { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
      {
        path: 'dashboard',
        title: 'Dashboard - FinOps',
        loadComponent: () =>
          import('@features/dashboard/dashboard.component').then((m) => m.DashboardComponent),
      },
      {
        path: 'change-password',
        title: 'Change password - FinOps',
        loadComponent: () =>
          import('@features/auth/change-password.component').then((m) => m.ChangePasswordComponent),
      },

      // Accounting
      {
        path: 'chart-of-accounts',
        title: 'Chart of Accounts - FinOps',
        loadComponent: () =>
          import('@features/accounting/account-list.component').then((m) => m.AccountListComponent),
      },
      {
        path: 'chart-of-accounts/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New account - FinOps',
        loadComponent: () =>
          import('@features/accounting/account-form.component').then((m) => m.AccountFormComponent),
      },
      {
        path: 'chart-of-accounts/:id',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit account - FinOps',
        loadComponent: () =>
          import('@features/accounting/account-form.component').then((m) => m.AccountFormComponent),
      },
      {
        path: 'journal-entries',
        title: 'Journal Entries - FinOps',
        loadComponent: () =>
          import('@features/accounting/journal-list.component').then((m) => m.JournalListComponent),
      },
      {
        path: 'journal-entries/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New journal - FinOps',
        loadComponent: () =>
          import('@features/accounting/journal-form.component').then((m) => m.JournalFormComponent),
      },
      {
        path: 'journal-entries/:id/edit',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit journal - FinOps',
        loadComponent: () =>
          import('@features/accounting/journal-form.component').then((m) => m.JournalFormComponent),
      },
      {
        path: 'journal-entries/:id',
        title: 'Journal - FinOps',
        loadComponent: () =>
          import('@features/accounting/journal-detail.component').then((m) => m.JournalDetailComponent),
      },
      {
        path: 'general-ledger',
        title: 'General Ledger - FinOps',
        loadComponent: () =>
          import('@features/accounting/general-ledger.component').then((m) => m.GeneralLedgerComponent),
      },

      // Reports
      {
        path: 'reports',
        title: 'Reports - FinOps',
        loadComponent: () =>
          import('@features/reports/reports-home.component').then((m) => m.ReportsHomeComponent),
      },
      {
        path: 'reports/trial-balance',
        title: 'Trial Balance - FinOps',
        loadComponent: () =>
          import('@features/reports/trial-balance.component').then((m) => m.TrialBalanceComponent),
      },
      {
        path: 'reports/profit-and-loss',
        title: 'Profit and Loss - FinOps',
        loadComponent: () =>
          import('@features/reports/profit-and-loss.component').then((m) => m.ProfitAndLossComponent),
      },

      // Administration
      {
        path: 'user-management',
        canActivate: [roleGuard(Roles.admin)],
        title: 'User Management - FinOps',
        loadComponent: () =>
          import('@features/admin/user-list.component').then((m) => m.UserListComponent),
      },
      {
        path: 'settings',
        title: 'Settings - FinOps',
        loadComponent: () =>
          import('@features/admin/settings.component').then((m) => m.SettingsComponent),
      },
      {
        path: 'audit-log',
        canActivate: [roleGuard(Roles.admin, Roles.controller, Roles.viewer)],
        title: 'Audit Log - FinOps',
        loadComponent: () =>
          import('@features/admin/audit-log.component').then((m) => m.AuditLogComponent),
      },

      // Receivables
      {
        path: 'customers',
        title: 'Customers - FinOps',
        loadComponent: () =>
          import('@features/receivables/customer-list.component').then((m) => m.CustomerListComponent),
      },
      {
        path: 'customers/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New customer - FinOps',
        loadComponent: () =>
          import('@features/receivables/customer-form.component').then((m) => m.CustomerFormComponent),
      },
      {
        path: 'customers/:id',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit customer - FinOps',
        loadComponent: () =>
          import('@features/receivables/customer-form.component').then((m) => m.CustomerFormComponent),
      },
      {
        path: 'invoices',
        title: 'Invoices - FinOps',
        loadComponent: () =>
          import('@features/receivables/invoice-list.component').then((m) => m.InvoiceListComponent),
      },
      {
        path: 'invoices/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New invoice - FinOps',
        loadComponent: () =>
          import('@features/receivables/invoice-form.component').then((m) => m.InvoiceFormComponent),
      },
      {
        path: 'invoices/:id/edit',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit invoice - FinOps',
        loadComponent: () =>
          import('@features/receivables/invoice-form.component').then((m) => m.InvoiceFormComponent),
      },
      {
        path: 'invoices/:id',
        title: 'Invoice - FinOps',
        loadComponent: () =>
          import('@features/receivables/invoice-detail.component').then((m) => m.InvoiceDetailComponent),
      },
      {
        path: 'receipts',
        title: 'Receipts - FinOps',
        loadComponent: () =>
          import('@features/receivables/receipt-list.component').then((m) => m.ReceiptListComponent),
      },
      {
        path: 'receipts/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Record receipt - FinOps',
        loadComponent: () =>
          import('@features/receivables/receipt-form.component').then((m) => m.ReceiptFormComponent),
      },
      {
        path: 'receipts/:id',
        title: 'Receipt - FinOps',
        loadComponent: () =>
          import('@features/receivables/receipt-detail.component').then((m) => m.ReceiptDetailComponent),
      },

      // Payables
      {
        path: 'vendors',
        title: 'Vendors - FinOps',
        loadComponent: () =>
          import('@features/payables/vendor-list.component').then((m) => m.VendorListComponent),
      },
      {
        path: 'vendors/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New vendor - FinOps',
        loadComponent: () =>
          import('@features/payables/vendor-form.component').then((m) => m.VendorFormComponent),
      },
      {
        path: 'vendors/:id',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit vendor - FinOps',
        loadComponent: () =>
          import('@features/payables/vendor-form.component').then((m) => m.VendorFormComponent),
      },
      {
        path: 'bills',
        title: 'Bills - FinOps',
        loadComponent: () =>
          import('@features/payables/bill-list.component').then((m) => m.BillListComponent),
      },
      {
        path: 'bills/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New bill - FinOps',
        loadComponent: () =>
          import('@features/payables/bill-form.component').then((m) => m.BillFormComponent),
      },
      {
        path: 'bills/:id/edit',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit bill - FinOps',
        loadComponent: () =>
          import('@features/payables/bill-form.component').then((m) => m.BillFormComponent),
      },
      {
        path: 'bills/:id',
        title: 'Bill - FinOps',
        loadComponent: () =>
          import('@features/payables/bill-detail.component').then((m) => m.BillDetailComponent),
      },
      {
        path: 'payments',
        title: 'Payments - FinOps',
        loadComponent: () =>
          import('@features/payables/payment-list.component').then((m) => m.PaymentListComponent),
      },
      {
        path: 'payments/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'New payment - FinOps',
        loadComponent: () =>
          import('@features/payables/payment-form.component').then((m) => m.PaymentFormComponent),
      },
      {
        path: 'payments/:id/edit',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Edit payment - FinOps',
        loadComponent: () =>
          import('@features/payables/payment-form.component').then((m) => m.PaymentFormComponent),
      },
      {
        path: 'payments/:id',
        title: 'Payment - FinOps',
        loadComponent: () =>
          import('@features/payables/payment-detail.component').then((m) => m.PaymentDetailComponent),
      },

      // Banking
      {
        path: 'banking',
        title: 'Banking - FinOps',
        loadComponent: () =>
          import('@features/banking/banking.component').then((m) => m.BankingComponent),
      },
      {
        path: 'banking/accounts/new',
        canActivate: [roleGuard(Roles.controller)],
        title: 'New bank account - FinOps',
        loadComponent: () =>
          import('@features/banking/bank-account-form.component').then((m) => m.BankAccountFormComponent),
      },
      {
        path: 'banking/accounts/:id',
        canActivate: [roleGuard(Roles.controller)],
        title: 'Edit bank account - FinOps',
        loadComponent: () =>
          import('@features/banking/bank-account-form.component').then((m) => m.BankAccountFormComponent),
      },
      {
        path: 'banking/transactions/new',
        canActivate: [roleGuard(Roles.controller, Roles.accountant)],
        title: 'Record movement - FinOps',
        loadComponent: () =>
          import('@features/banking/bank-transaction-form.component').then(
            (m) => m.BankTransactionFormComponent,
          ),
      },

      // Aging reports: one component, two routes.
      {
        path: 'reports/ar-aging',
        data: { mode: 'receivables' },
        title: 'Receivables Aging - FinOps',
        loadComponent: () =>
          import('@features/reports/aging-report.component').then((m) => m.AgingReportComponent),
      },
      {
        path: 'reports/ap-aging',
        data: { mode: 'payables' },
        title: 'Payables Aging - FinOps',
        loadComponent: () =>
          import('@features/reports/aging-report.component').then((m) => m.AgingReportComponent),
      },

      {
        path: '**',
        loadComponent: () =>
          import('@features/misc/not-found.component').then((m) => m.NotFoundComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
