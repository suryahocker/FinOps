import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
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
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { AgingReport } from '../shared-finance/finance.models';
import { AgingService } from '../shared-finance/banking.service';

/**
 * Receivables and payables aging. One component serves both: the two reports have identical
 * buckets (BR-008) and differ only in which side is being aged, which the route supplies.
 */
@Component({
  selector: 'fin-aging-report',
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
    <fin-page-header
      [heading]="heading()"
      [trail]="['Reports', heading()]"
      [subheading]="'Outstanding balances bucketed by how far past due they are.'"
    >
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

      @let report = data();

      @if (loading()) {
        <fin-loading-state message="Calculating balances..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (report) {
        @if (report.rows.length === 0) {
          <fin-empty-state
            [title]="'Nothing outstanding as at ' + report.asOfDate"
            [message]="emptyMessage()"
          />
        } @else {
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <thead>
                <tr>
                  <th scope="col">Code</th>
                  <th scope="col">{{ partyLabel() }}</th>
                  <th scope="col" class="fin-numeric">Current</th>
                  <th scope="col" class="fin-numeric">0-30</th>
                  <th scope="col" class="fin-numeric">31-60</th>
                  <th scope="col" class="fin-numeric">61-90</th>
                  <th scope="col" class="fin-numeric">90+</th>
                  <th scope="col" class="fin-numeric">Total</th>
                </tr>
              </thead>
              <tbody>
                @for (row of report.rows; track row.partyId) {
                  <tr>
                    <td class="fin-mono">{{ row.partyCode }}</td>
                    <td>{{ row.partyName }}</td>
                    <td class="fin-numeric">{{ row.current | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ row.days0To30 | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ row.days31To60 | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ row.days61To90 | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric fin-overdue-cell">
                      {{ row.over90 | finMoney: { blankWhenZero: true } }}
                    </td>
                    <td class="fin-numeric">{{ row.total | finMoney }}</td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <td colspan="2">Total as at {{ report.asOfDate | finDate }}</td>
                  <td class="fin-numeric">{{ report.totals.current | finMoney }}</td>
                  <td class="fin-numeric">{{ report.totals.days0To30 | finMoney }}</td>
                  <td class="fin-numeric">{{ report.totals.days31To60 | finMoney }}</td>
                  <td class="fin-numeric">{{ report.totals.days61To90 | finMoney }}</td>
                  <td class="fin-numeric">{{ report.totals.over90 | finMoney }}</td>
                  <td class="fin-numeric">{{ report.totals.total | finMoney }}</td>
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

      .fin-overdue-cell {
        color: var(--error);
      }
    `,
  ],
})
export class AgingReportComponent implements OnInit {
  private readonly agingService = inject(AgingService);

  /** Bound from the route's data, so one component serves both reports. */
  readonly mode = input<'receivables' | 'payables'>('receivables');

  protected readonly data = signal<AgingReport | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected asOfDate = new Date().toISOString().slice(0, 10);

  protected readonly heading = computed(() =>
    this.mode() === 'receivables' ? 'Receivables Aging' : 'Payables Aging',
  );

  protected readonly partyLabel = computed(() => (this.mode() === 'receivables' ? 'Customer' : 'Vendor'));

  protected readonly emptyMessage = computed(() =>
    this.mode() === 'receivables'
      ? 'Every issued invoice has been settled.'
      : 'Every received bill has been settled.',
  );

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    const request$ =
      this.mode() === 'receivables'
        ? this.agingService.receivables(this.asOfDate)
        : this.agingService.payables(this.asOfDate);

    request$.subscribe({
      next: (report) => {
        this.data.set(report);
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
