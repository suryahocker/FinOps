import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

/**
 * Inline SVG icons. Drawn in-house rather than pulled from an icon package: there is no runtime
 * fetch, they inherit currentColor, and the set stays small and consistent.
 */
export type IconName =
  | 'dashboard'
  | 'accounts'
  | 'ledger'
  | 'journal'
  | 'customers'
  | 'invoices'
  | 'receipts'
  | 'vendors'
  | 'bills'
  | 'payments'
  | 'banking'
  | 'reports'
  | 'users'
  | 'settings'
  | 'audit'
  | 'brand'
  | 'menu'
  | 'close'
  | 'plus'
  | 'check'
  | 'cross'
  | 'print'
  | 'logout'
  | 'chevron-right'
  | 'search';

const paths: Record<IconName, string> = {
  dashboard: 'M4 4h7v7H4zM13 4h7v4h-7zM13 10h7v10h-7zM4 13h7v7H4z',
  accounts: 'M4 5h16v14H4zM4 9h16M9 9v10',
  ledger: 'M6 3h12v18H6zM9 7h6M9 11h6M9 15h4',
  journal: 'M5 3h11l3 3v15H5zM8 8h8M8 12h8M8 16h5',
  customers: 'M8 11a3 3 0 1 0 0-6 3 3 0 0 0 0 6zM2 20a6 6 0 0 1 12 0M17 11a2.5 2.5 0 1 0 0-5M16 20h6a5 5 0 0 0-4-4.9',
  invoices: 'M6 3h9l4 4v14H6zM9 9h6M9 13h6M9 17h4',
  receipts: 'M5 3h14v18l-3-2-2 2-2-2-2 2-3-2zM9 8h6M9 12h6',
  vendors: 'M2 7h11v8H2zM13 10h4l3 3v2h-7zM6 19a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3zM17 19a1.5 1.5 0 1 0 0-3 1.5 1.5 0 0 0 0 3z',
  bills: 'M5 3h14v18H5zM8 8h8M8 12h8M8 16h8',
  payments: 'M2 6h20v12H2zM2 10h20M6 15h4',
  banking: 'M3 10 12 4l9 6M5 10v9h14v-9M9 19v-5h6v5',
  reports: 'M4 20V9M10 20V4M16 20v-7M22 20H2',
  users: 'M12 3 5 6v5c0 4.5 3 8 7 10 4-2 7-5.5 7-10V6z M9.5 12l1.8 1.8L15 10',
  settings: 'M12 9a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM12 3v2M12 19v2M4.2 7.2l1.4 1.4M18.4 15.4l1.4 1.4M3 12h2M19 12h2M4.2 16.8l1.4-1.4M18.4 8.6l1.4-1.4',
  audit: 'M6 3h9l4 4v14H6zM9 12l2 2 4-4',
  brand: 'M12 3a9 9 0 1 0 9 9h-9z M12 3v9h9A9 9 0 0 0 12 3z',
  menu: 'M4 7h16M4 12h16M4 17h16',
  close: 'M6 6l12 12M18 6L6 18',
  plus: 'M12 5v14M5 12h14',
  check: 'M5 13l4 4L19 7',
  cross: 'M6 6l12 12M18 6L6 18',
  print: 'M7 8V3h10v5M7 18H5v-6h14v6h-2M7 14h10v7H7z',
  logout: 'M15 4h4v16h-4M10 8l-4 4 4 4M6 12h9',
  'chevron-right': 'M9 6l6 6-6 6',
  search: 'M11 18a7 7 0 1 0 0-14 7 7 0 0 0 0 14zM16 16l5 5',
};

@Component({
  selector: 'fin-icon',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <svg
      [attr.width]="size()"
      [attr.height]="size()"
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      stroke-width="1.75"
      stroke-linecap="round"
      stroke-linejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      <path [attr.d]="path()" />
    </svg>
  `,
  styles: [':host { display: inline-flex; flex: none; }'],
})
export class IconComponent {
  readonly name = input.required<IconName>();
  readonly size = input(18);

  protected readonly path = computed(() => paths[this.name()]);
}
