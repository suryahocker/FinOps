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

      // Planned modules, shown honestly rather than hidden.
      ...['customers', 'invoices', 'receipts', 'vendors', 'bills', 'payments', 'banking'].map(
        (path) => ({
          path,
          title: 'Coming soon - FinOps',
          loadComponent: () =>
            import('@features/misc/coming-soon.component').then((m) => m.ComingSoonComponent),
        }),
      ),

      {
        path: '**',
        loadComponent: () =>
          import('@features/misc/not-found.component').then((m) => m.NotFoundComponent),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
