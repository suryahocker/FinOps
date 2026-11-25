import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { AccountType, accountTypeLabels } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { TrialBalance } from './report.models';
import { ReportService } from './report.service';

@Component({
  selector: 'fin-trial-balance',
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
    AccountingDatePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header heading="Trial Balance" [trail]="['Reports', 'Trial Balance']">
      <button headerActions type="button" class="fin-btn fin-no-print" (click)="print()">
        <fin-icon name="print" [size]="15" /> Print
      </button>
    </fin-page-header>

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded fin-no-print">
        <div class="fin-field">
          <label for="asOf">As at</label>
          <input id="asOf" class="fin-input" type="date" [(ngModel)]="asOfDate" />
        </div>
        <button type="button" class="fin-btn" (click)="load()">Run report</button>
      </div>

      @let data = report();

      @if (loading()) {
        <fin-loading-state message="Calculating balances..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (data) {
        <div
          class="fin-integrity"
          [class.fin-integrity--ok]="data.isBalanced"
          role="status"
        >
          @if (data.isBalanced) {
            <fin-icon name="check" [size]="15" />
            <span>Debits equal credits as at {{ data.asOfDate | finDate }}.</span>
          } @else {
            <span>
              Debits and credits do not agree. This indicates a data integrity problem and should
              be investigated before relying on any report.
            </span>
          }
        </div>

        @if (data.rows.length === 0) {
          <fin-empty-state
            title="No posted balances"
            message="Post a journal entry and it will appear here."
          />
        } @else {
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <thead>
                <tr>
                  <th scope="col">Code</th>
                  <th scope="col">Account</th>
                  <th scope="col">Type</th>
                  <th scope="col" class="fin-numeric">Debit</th>
                  <th scope="col" class="fin-numeric">Credit</th>
                </tr>
              </thead>
              <tbody>
                @for (row of data.rows; track row.accountId) {
                  <tr>
                    <td class="fin-mono">{{ row.accountCode }}</td>
                    <td>{{ row.accountName }}</td>
                    <td class="fin-muted">{{ typeLabel(row.accountType) }}</td>
                    <td class="fin-numeric">{{ row.debit | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ row.credit | finMoney: { blankWhenZero: true } }}</td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <td colspan="3">Totals</td>
                  <td class="fin-numeric">{{ data.totalDebit | finMoney }}</td>
                  <td class="fin-numeric">{{ data.totalCredit | finMoney }}</td>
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

      .fin-integrity {
        display: flex;
        gap: 0.5rem;
        align-items: center;
        padding: 0.75rem 1.25rem;
        border-bottom: 1px solid var(--border);
        color: var(--error);
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-integrity--ok {
        color: var(--success);
      }
    `,
  ],
})
export class TrialBalanceComponent {
  private readonly reportService = inject(ReportService);

  protected readonly report = signal<TrialBalance | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected asOfDate = new Date().toISOString().slice(0, 10);

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.reportService.trialBalance(this.asOfDate).subscribe({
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

  protected typeLabel(type: AccountType): string {
    return accountTypeLabels[type];
  }

  protected print(): void {
    window.print();
  }
}
