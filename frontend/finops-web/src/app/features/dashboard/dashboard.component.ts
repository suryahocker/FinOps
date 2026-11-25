import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { IconComponent } from '@shared/components/icon.component';
import { KpiCardComponent } from '@shared/components/kpi-card.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { JournalService } from '../accounting/journal.service';
import { BarChartComponent } from './bar-chart.component';
import { DashboardSummary } from './dashboard.models';
import { DashboardService } from './dashboard.service';
import { DonutChartComponent } from './donut-chart.component';

@Component({
  selector: 'fin-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    KpiCardComponent,
    StatusBadgeComponent,
    BarChartComponent,
    DonutChartComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    IconComponent,
    MoneyPipe,
    AccountingDatePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="Dashboard"
      [trail]="['Dashboard']"
      [subheading]="subheading()"
    />

    @let data = summary();

    @if (loading()) {
      <fin-loading-state message="Loading the dashboard..." />
    } @else if (failure()) {
      <fin-error-state [message]="failure()!" (retry)="load()" />
    } @else if (data) {
      <section class="fin-kpis" aria-label="Key financial metrics">
        @for (kpi of data.kpis; track kpi.key) {
          <fin-kpi-card
            [title]="kpi.title"
            [amount]="kpi.amount"
            [currencyCode]="data.currencyCode"
            [changePercent]="kpi.changePercent"
            [increaseIsFavourable]="kpi.increaseIsFavourable"
            [accent]="accentFor(kpi.key)"
          />
        }
      </section>

      <section class="fin-charts">
        <fin-panel title="Revenue vs Expenses" description="Monthly totals from posted entries">
          @if (hasMovements()) {
            <fin-bar-chart [data]="data.monthlyMovements" />
          } @else {
            <fin-empty-state
              title="No posted activity yet"
              message="Post a journal entry and the trend will appear here."
            />
          }
        </fin-panel>

        <fin-panel title="Expense Breakdown" description="Current month by account">
          @if (data.expenseBreakdown.length > 0) {
            <fin-donut-chart [data]="data.expenseBreakdown" />
          } @else {
            <fin-empty-state
              title="No expenses this period"
              message="Expense accounts with posted activity appear here."
            />
          }
        </fin-panel>
      </section>

      <section class="fin-lower">
        <fin-panel
          title="Recent Transactions"
          description="Latest postings across the ledger"
          [flush]="true"
        >
          <a panelActions [routerLink]="ledgerRoute" class="fin-panel-link">
            View ledger <fin-icon name="chevron-right" [size]="14" />
          </a>

          @if (data.recentTransactions.length === 0) {
            <fin-empty-state title="Nothing posted yet" message="Posted journal lines appear here." />
          } @else {
            <div class="fin-table-wrap">
              <table class="fin-table">
                <thead>
                  <tr>
                    <th scope="col">Journal</th>
                    <th scope="col">Date</th>
                    <th scope="col">Description</th>
                    <th scope="col">Account</th>
                    <th scope="col" class="fin-numeric">Amount</th>
                    <th scope="col">Status</th>
                  </tr>
                </thead>
                <tbody>
                  @for (row of data.recentTransactions; track row.journalId + '-' + row.accountId) {
                    <tr>
                      <td class="fin-mono">
                        <a [routerLink]="journalLink(row.journalId)">{{ row.journalNumber }}</a>
                      </td>
                      <td>{{ row.journalDate | finDate }}</td>
                      <td class="fin-truncate">{{ row.description }}</td>
                      <td class="fin-muted">{{ row.accountCode }} - {{ row.accountName }}</td>
                      <td class="fin-numeric">{{ row.amount | finMoney }}</td>
                      <td><fin-status-badge [status]="row.status" /></td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          }
        </fin-panel>

        @if (canApprove()) {
          <fin-panel
            title="Pending Approvals"
            description="Journal entries awaiting your review"
            [flush]="true"
          >
            <span panelActions class="fin-count">{{ data.pendingApprovals.length }} open</span>

            @if (data.pendingApprovals.length === 0) {
              <fin-empty-state
                title="Nothing to review"
                message="Entries submitted by other users appear here."
              />
            } @else {
              <ul class="fin-approvals">
                @for (item of data.pendingApprovals; track item.id) {
                  <li>
                    <div class="fin-approvals__head">
                      <div>
                        <a class="fin-mono" [routerLink]="journalLink(item.id)">{{ item.journalNumber }}</a>
                        <p class="fin-approvals__desc">{{ item.description }}</p>
                        <p class="fin-muted fin-approvals__meta">
                          Submitted by {{ item.submittedByName ?? 'unknown' }}
                        </p>
                      </div>
                      <p class="fin-approvals__amount">{{ item.amount | finMoney }}</p>
                    </div>
                    <div class="fin-approvals__actions">
                      <a class="fin-btn fin-btn--sm" [routerLink]="journalLink(item.id)">Review</a>
                      <button
                        type="button"
                        class="fin-btn fin-btn--sm fin-btn--success"
                        [disabled]="busyId() === item.id"
                        (click)="approve(item.id, item.journalNumber, item.amount)"
                      >
                        <fin-icon name="check" [size]="14" /> Approve
                      </button>
                      <button
                        type="button"
                        class="fin-btn fin-btn--sm fin-btn--danger"
                        [disabled]="busyId() === item.id"
                        (click)="reject(item.id, item.journalNumber)"
                      >
                        <fin-icon name="cross" [size]="14" /> Reject
                      </button>
                    </div>
                  </li>
                }
              </ul>
            }
          </fin-panel>
        }
      </section>
    }
  `,
  styles: [
    `
      .fin-kpis {
        display: grid;
        gap: 1rem;
        grid-template-columns: repeat(auto-fit, minmax(14rem, 1fr));
      }

      .fin-charts,
      .fin-lower {
        display: grid;
        gap: 1.5rem;
        margin-top: 1.5rem;
      }

      @media (min-width: 1280px) {
        .fin-charts {
          grid-template-columns: 3fr 2fr;
        }

        .fin-lower {
          grid-template-columns: 2fr 1fr;
        }
      }

      .fin-panel-link {
        display: inline-flex;
        gap: 0.25rem;
        align-items: center;
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-count {
        padding: 0.125rem 0.5rem;
        border-radius: var(--radius-pill);
        background: rgb(217 119 6 / 10%);
        color: var(--pending);
        font-size: 0.6875rem;
        font-weight: 600;
      }

      .fin-truncate {
        max-width: 18rem;
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }

      .fin-approvals {
        margin: 0;
        padding: 0;
        list-style: none;
      }

      .fin-approvals li {
        display: flex;
        flex-direction: column;
        gap: 0.625rem;
        padding: 0.875rem 1.25rem;
        border-bottom: 1px solid var(--border);
      }

      .fin-approvals__head {
        display: flex;
        gap: 0.75rem;
        justify-content: space-between;
      }

      .fin-approvals__desc {
        margin: 0.125rem 0 0;
        font-size: 0.8125rem;
      }

      .fin-approvals__meta {
        margin: 0.25rem 0 0;
        font-size: 0.75rem;
      }

      .fin-approvals__amount {
        margin: 0;
        color: var(--navy);
        font-variant-numeric: tabular-nums;
        font-weight: 600;
        white-space: nowrap;
      }

      .fin-approvals__actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.375rem;
      }
    `,
  ],
})
export class DashboardComponent {
  private readonly dashboardService = inject(DashboardService);
  private readonly journalService = inject(JournalService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly summary = signal<DashboardSummary | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);
  protected readonly busyId = signal<number | null>(null);

  protected readonly canApprove = this.auth.canApprove;
  protected readonly ledgerRoute = AppRoutes.generalLedger;

  protected readonly subheading = computed(() => {
    const data = this.summary();
    const name = this.auth.currentUser()?.fullName ?? '';

    return data
      ? `Welcome back${name ? ', ' + name.split(' ')[0] : ''}. Period ${data.periodLabel}, amounts in ${data.currencyCode}.`
      : '';
  });

  protected readonly hasMovements = computed(() =>
    (this.summary()?.monthlyMovements ?? []).some(
      (point) => point.revenue !== 0 || point.expenses !== 0,
    ),
  );

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.dashboardService.getSummary().subscribe({
      next: (data) => {
        this.summary.set(data);
        this.loading.set(false);
      },
      error: (error: ProblemDetails) => {
        this.failure.set(error.title);
        this.loading.set(false);
      },
    });
  }

  protected accentFor(key: string): string {
    switch (key) {
      case 'revenue':
        return 'var(--teal)';
      case 'expenses':
        return 'var(--navy)';
      case 'receivable':
        return 'var(--info)';
      default:
        return 'var(--pending)';
    }
  }

  protected journalLink(id: number): string {
    return AppRoutes.journalDetail(id);
  }

  /** Approval is a control action, so it always passes through a confirmation. */
  protected async approve(id: number, journalNumber: string, amount: number): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Approve ${journalNumber}?`,
      `This approves the entry for ${amount.toFixed(2)}. It can then be posted to the ledger.`,
    );

    if (!confirmed) {
      return;
    }

    const journal = await this.loadRowVersion(id);
    if (!journal) {
      return;
    }

    this.busyId.set(id);
    this.journalService.approve(id, journal).subscribe({
      next: () => {
        this.notifications.success(`${journalNumber} approved.`);
        this.busyId.set(null);
        this.load();
      },
      error: () => this.busyId.set(null),
    });
  }

  protected async reject(id: number, journalNumber: string): Promise<void> {
    const result = await this.confirmService.askWithReason(
      `Reject ${journalNumber}?`,
      'The entry returns to draft for the submitter to correct. The reason is recorded in the audit trail.',
    );

    if (!result.confirmed || !result.reason) {
      return;
    }

    const journal = await this.loadRowVersion(id);
    if (!journal) {
      return;
    }

    this.busyId.set(id);
    this.journalService.reject(id, result.reason, journal).subscribe({
      next: () => {
        this.notifications.success(`${journalNumber} returned to draft.`);
        this.busyId.set(null);
        this.load();
      },
      error: () => this.busyId.set(null),
    });
  }

  /** The queue carries no row version, so the current one is fetched before acting. */
  private loadRowVersion(id: number): Promise<string | null> {
    return new Promise((resolve) => {
      this.journalService.get(id).subscribe({
        next: (journal) => resolve(journal.rowVersion),
        error: () => resolve(null),
      });
    });
  }
}
