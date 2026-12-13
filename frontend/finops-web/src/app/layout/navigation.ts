import { IconName } from '@shared/components/icon.component';

import { AppRoutes } from '@core/constants/app-routes';
import { RoleName, Roles, allRoles } from '@core/constants/roles';

export interface NavItem {
  label: string;
  route: string;
  icon: IconName;
  /** Roles that may see the item. The server enforces the same rule on every endpoint. */
  roles: readonly RoleName[];
  /** Set while a module is not yet implemented, so the shell can say so honestly. */
  comingSoon?: boolean;
}

export interface NavGroup {
  label: string;
  items: NavItem[];
}

/**
 * The navigation groups agreed with the prototype. Items for modules that are not built yet are
 * marked rather than hidden, so the roadmap is visible and nothing promises more than it does.
 */
export const navGroups: NavGroup[] = [
  {
    label: 'Overview',
    items: [
      { label: 'Dashboard', route: AppRoutes.dashboard, icon: 'dashboard', roles: allRoles },
    ],
  },
  {
    label: 'Accounting',
    items: [
      { label: 'Chart of Accounts', route: AppRoutes.accounts, icon: 'accounts', roles: allRoles },
      { label: 'General Ledger', route: AppRoutes.generalLedger, icon: 'ledger', roles: allRoles },
      { label: 'Journal Entries', route: AppRoutes.journals, icon: 'journal', roles: allRoles },
    ],
  },
  {
    label: 'Receivables',
    items: [
      { label: 'Customers', route: AppRoutes.customers, icon: 'customers', roles: allRoles },
      { label: 'Invoices', route: AppRoutes.invoices, icon: 'invoices', roles: allRoles },
      { label: 'Receipts', route: AppRoutes.receipts, icon: 'receipts', roles: allRoles },
    ],
  },
  {
    label: 'Payables',
    items: [
      { label: 'Vendors', route: AppRoutes.vendors, icon: 'vendors', roles: allRoles },
      { label: 'Bills', route: AppRoutes.bills, icon: 'bills', roles: allRoles },
      { label: 'Payments', route: AppRoutes.payments, icon: 'payments', roles: allRoles },
    ],
  },
  {
    label: 'Treasury & Insights',
    items: [
      { label: 'Banking', route: AppRoutes.banking, icon: 'banking', roles: allRoles },
      { label: 'Reports', route: AppRoutes.reports, icon: 'reports', roles: allRoles },
    ],
  },
  {
    label: 'Administration',
    items: [
      { label: 'User Management', route: AppRoutes.users, icon: 'users', roles: [Roles.admin] },
      { label: 'Settings', route: AppRoutes.settings, icon: 'settings', roles: allRoles },
      {
        label: 'Audit Log',
        route: AppRoutes.auditLog,
        icon: 'audit',
        roles: [Roles.admin, Roles.controller, Roles.viewer],
      },
    ],
  },
];
