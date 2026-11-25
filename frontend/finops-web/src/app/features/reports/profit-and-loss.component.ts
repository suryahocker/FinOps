import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { ProblemDetails } from '@core/models/problem-details';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { ProfitAndLoss } from './report.models';
import { ReportService } from './report.service';

@Component({
  selector: 'fin-profit-and-loss',
  standalone: true,
  imports: [
    FormsModule,
    PageHeaderComponent,
    PanelComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    IconComponent,
    MoneyPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header heading="Profit & Loss" [trail]="['Reports', 'Profit & Loss']">
      <button headerActions type="button" class="fin-btn fin-no-print" (click)="print()">
        <fin-icon name="print" [size]="15" /> Print
      </button>
    </fin-page-header>

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded fin-no-print">
        <div class="fin-field">
          <label for="from">From</label>
          <input id="from" class="fin-input" type="date" [(ngModel)]="fromDate" />
        </div>
        <div class="fin-field">
          <label for="to">To</label>
          <input id="to" class="fin-input" type="date" [(ngModel)]="toDate" />
        </div>
        <button type="button" class="fin-btn" (click)="load()">Run report</button>
      </div>

      @let data = report();

      @if (loading()) {
        <fin-loading-state message="Calculating the result..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (data) {
        @if (data.revenue.length === 0 && data.expenses.length === 0) {
          <fin-empty-state
            title="No revenue or expenses in this period"
            message="Post entries against revenue or expense accounts to see a result."
          />
        } @else {
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <tbody>
                <tr class="fin-pl-section">
                  <th colspan="2" scope="colgroup">Revenue</th>
                </tr>
                @for (row of data.revenue; track row.accountId) {
                  <tr>
                    <td><span class="fin-mono">{{ row.accountCode }}</span> {{ row.accountName }}</td>
                    <td class="fin-numeric">{{ row.amount | finMoney }}</td>
                  </tr>
                }
                <tr class="fin-pl-subtotal">
                  <td>Total revenue</td>
                  <td class="fin-numeric">{{ data.totalRevenue | finMoney }}</td>
                </tr>

                <tr class="fin-pl-section">
                  <th colspan="2" scope="colgroup">Expenses</th>
                </tr>
                @for (row of data.expenses; track row.accountId) {
                  <tr>
                    <td><span class="fin-mono">{{ row.accountCode }}</span> {{ row.accountName }}</td>
                    <td class="fin-numeric">{{ row.amount | finMoney }}</td>
                  </tr>
                }
                <tr class="fin-pl-subtotal">
                  <td>Total expenses</td>
                  <td class="fin-numeric">{{ data.totalExpenses | finMoney }}</td>
                </tr>
              </tbody>
              <tfoot>
                <tr>
                  <td>Net {{ data.netProfit >= 0 ? 'profit' : 'loss' }}</td>
                  <td class="fin-numeric" [class.fin-negative]="data.netProfit < 0">
                    {{ data.netProfit | finMoney }}
                  </td>
                </tr>
              </tfoot>
            </table>
          </div>
        }
      }
    </fin-panel>
  `,
  styles: [
    `
      .fin-filters--padded {
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
        margin-bottom: 0;
      }

      .fin-pl-section th {
        padding: 0.75rem;
        background: var(--muted);
        color: var(--navy);
        font-size: 0.75rem;
        letter-spacing: 0.04em;
        text-align: left;
        text-transform: uppercase;
      }

      .fin-pl-subtotal td {
        font-weight: 600;
      }

      .fin-negative {
        color: var(--error);
      }
    `,
  ],
})
export class ProfitAndLossComponent {
  private readonly reportService = inject(ReportService);

  protected readonly report = signal<ProfitAndLoss | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected fromDate = new Date(new Date().getFullYear(), 0, 1).toISOString().slice(0, 10);
  protected toDate = new Date().toISOString().slice(0, 10);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.reportService.profitAndLoss(this.fromDate, this.toDate).subscribe({
      next: (data) => {
        this.report.set(data);
        this.loading.set(false);
      },
      error: (error: ProblemDetails) => {
        this.failure.set(error.title);
        this.loading.set(false);
      },
    });
  }

  protected print(): void {
    window.print();
  }
}
