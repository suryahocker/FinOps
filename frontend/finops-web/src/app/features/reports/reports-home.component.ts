import { ChangeDetectionStrategy, Component } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';

@Component({
  selector: 'fin-reports-home',
  standalone: true,
  imports: [RouterLink, PageHeaderComponent, PanelComponent, IconComponent],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="Reports"
      [trail]="['Reports']"
      subheading="Trial Balance, General Ledger and Profit & Loss, all from posted entries."
    />

    <div class="fin-report-cards">
      @for (report of reports; track report.route) {
        <a class="fin-report-card" [routerLink]="report.route">
          <span class="fin-report-card__icon"><fin-icon name="reports" [size]="20" /></span>
          <strong>{{ report.title }}</strong>
          <span class="fin-muted">{{ report.description }}</span>
        </a>
      }
    </div>
  `,
  styles: [
    `
      .fin-report-cards {
        display: grid;
        gap: 1rem;
        grid-template-columns: repeat(auto-fit, minmax(16rem, 1fr));
      }

      .fin-report-card {
        display: flex;
        flex-direction: column;
        gap: 0.375rem;
        padding: 1.25rem;
        border: 1px solid var(--border);
        border-radius: var(--radius);
        background: var(--card);
        color: var(--foreground);
        box-shadow: var(--shadow-sm);

        &:hover {
          border-color: var(--teal);
          text-decoration: none;
        }
      }

      .fin-report-card__icon {
        display: grid;
        width: 2.25rem;
        height: 2.25rem;
        margin-bottom: 0.25rem;
        border-radius: var(--radius-sm);
        background: var(--accent);
        color: var(--teal);
        place-items: center;
      }

      .fin-report-card strong {
        color: var(--navy);
      }

      .fin-report-card span {
        font-size: 0.8125rem;
      }
    `,
  ],
})
export class ReportsHomeComponent {
  protected readonly reports = [
    {
      title: 'Trial Balance',
      description: 'Account balances as at a date, with debit and credit totals that must agree.',
      route: AppRoutes.trialBalance,
    },
    {
      title: 'General Ledger',
      description: 'Posted activity and a running balance for one account.',
      route: AppRoutes.generalLedger,
    },
    {
      title: 'Profit & Loss',
      description: 'Revenue and expenses for a period, with the resulting net profit.',
      route: AppRoutes.profitAndLoss,
    },
  ];
}
