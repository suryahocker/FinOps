import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { ProblemDetails } from '@core/models/problem-details';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PaginatorComponent } from '@shared/components/paginator.component';
import { PanelComponent } from '@shared/components/panel.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { AccountListItem } from './account.models';
import { AccountService } from './account.service';
import { LedgerResult } from './ledger.models';
import { LedgerService } from './ledger.service';

@Component({
  selector: 'fin-general-ledger',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    PaginatorComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    MoneyPipe,
    AccountingDatePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="General Ledger"
      [trail]="['General Ledger']"
      subheading="Posted entries only, with a running balance in the account's natural direction."
    />

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded">
        <div class="fin-field">
          <label for="account">Account</label>
          <select id="account" class="fin-select" [(ngModel)]="accountId" (change)="load()">
            <option [ngValue]="0" disabled>Select an account</option>
            @for (account of accounts(); track account.id) {
              <option [ngValue]="account.id">{{ account.accountCode }} - {{ account.name }}</option>
            }
          </select>
        </div>
        <div class="fin-field">
          <label for="from">From</label>
          <input id="from" class="fin-input" type="date" [(ngModel)]="fromDate" />
        </div>
        <div class="fin-field">
          <label for="to">To</label>
          <input id="to" class="fin-input" type="date" [(ngModel)]="toDate" />
        </div>
        <button type="button" class="fin-btn" [disabled]="accountId === 0" (click)="load()">Apply</button>
      </div>

      @let result = ledger();

      @if (accountId === 0) {
        <fin-empty-state
          title="Choose an account"
          message="Pick an account above to see its posted activity and balance."
        />
      } @else if (loading()) {
        <fin-loading-state message="Loading the ledger..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (result) {
        <div class="fin-ledger-summary">
          <div>
            <p class="fin-muted">Opening balance</p>
            <p class="fin-ledger-summary__value">{{ result.openingBalance | finMoney }}</p>
          </div>
          <div>
            <p class="fin-muted">Total debits</p>
            <p class="fin-ledger-summary__value">{{ result.totalDebit | finMoney }}</p>
          </div>
          <div>
            <p class="fin-muted">Total credits</p>
            <p class="fin-ledger-summary__value">{{ result.totalCredit | finMoney }}</p>
          </div>
          <div>
            <p class="fin-muted">Closing balance</p>
            <p class="fin-ledger-summary__value fin-ledger-summary__value--strong">
              {{ result.closingBalance | finMoney }}
            </p>
          </div>
        </div>

        @if (result.rows.items.length === 0) {
          <fin-empty-state
            title="No posted activity in this range"
            message="Widen the dates, or post a journal against this account."
          />
        } @else {
          <div class="fin-table-wrap">
            <table class="fin-table">
              <thead>
                <tr>
                  <th scope="col">Journal</th>
                  <th scope="col">Date</th>
                  <th scope="col">Description</th>
                  <th scope="col" class="fin-numeric">Debit</th>
                  <th scope="col" class="fin-numeric">Credit</th>
                  <th scope="col" class="fin-numeric">Balance</th>
                </tr>
              </thead>
              <tbody>
                @for (row of result.rows.items; track row.journalId + '-' + row.journalNumber + '-' + row.runningBalance) {
                  <tr>
                    <td class="fin-mono">
                      <a [routerLink]="journalRoute(row.journalId)">{{ row.journalNumber }}</a>
                    </td>
                    <td>{{ row.journalDate | finDate }}</td>
                    <td>{{ row.description }}</td>
                    <td class="fin-numeric">{{ row.debit | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ row.credit | finMoney: { blankWhenZero: true } }}</td>
                    <td class="fin-numeric">{{ row.runningBalance | finMoney }}</td>
                  </tr>
                }
              </tbody>
            </table>
          </div>

          <fin-paginator
            [page]="result.rows.page"
            [pageSize]="result.rows.pageSize"
            [totalCount]="result.rows.totalCount"
            [totalPages]="result.rows.totalPages"
            (pageChange)="goToPage($event)"
            (pageSizeChange)="changePageSize($event)"
          />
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

      .fin-ledger-summary {
        display: grid;
        gap: 1rem;
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
        background: var(--background);
        grid-template-columns: repeat(auto-fit, minmax(9rem, 1fr));
      }

      .fin-ledger-summary p {
        margin: 0;
        font-size: 0.75rem;
      }

      .fin-ledger-summary__value {
        margin-top: 0.125rem !important;
        color: var(--navy);
        font-size: 1rem !important;
        font-variant-numeric: tabular-nums;
        font-weight: 600;
      }

      .fin-ledger-summary__value--strong {
        color: var(--teal);
      }
    `,
  ],
})
export class GeneralLedgerComponent {
  private readonly ledgerService = inject(LedgerService);
  private readonly accountService = inject(AccountService);

  protected readonly accounts = signal<AccountListItem[]>([]);
  protected readonly ledger = signal<LedgerResult | null>(null);
  protected readonly loading = signal(false);
  protected readonly failure = signal<string | null>(null);

  protected accountId = 0;
  protected fromDate = '';
  protected toDate = '';

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.accountService.list({ page: 1, pageSize: 200 }).subscribe({
      next: (result) => this.accounts.set(result.items),
      error: () => this.accounts.set([]),
    });
  }

  protected load(): void {
    if (this.accountId === 0) {
      return;
    }

    this.loading.set(true);
    this.failure.set(null);

    this.ledgerService
      .getAccountLedger({
        accountId: this.accountId,
        fromDate: this.fromDate,
        toDate: this.toDate,
        page: this.currentPage,
        pageSize: this.currentPageSize,
      })
      .subscribe({
        next: (result) => {
          this.ledger.set(result);
          this.loading.set(false);
        },
        error: (error: ProblemDetails) => {
          this.failure.set(error.title);
          this.loading.set(false);
        },
      });
  }

  protected goToPage(page: number): void {
    this.currentPage = page;
    this.load();
  }

  protected changePageSize(pageSize: number): void {
    this.currentPageSize = pageSize;
    this.currentPage = 1;
    this.load();
  }

  protected journalRoute(id: number): string {
    return AppRoutes.journalDetail(id);
  }
}
