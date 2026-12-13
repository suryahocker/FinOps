import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { BankTransactionType, PostingStatus, bankTransactionTypeLabels } from '@core/models/enums';
import { PagedResult, emptyPage } from '@core/models/paged-result';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PaginatorComponent } from '@shared/components/paginator.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import {
  BankAccountListItem,
  BankTransaction,
} from '../shared-finance/finance.models';
import { BankAccountService, BankTransactionService } from '../shared-finance/banking.service';

/**
 * The banking screen: the bank accounts with their ledger balances, and the cash movements
 * recorded against them. A balance always comes from the ledger account the bank account posts
 * through, so this screen and the general ledger can never disagree.
 */
@Component({
  selector: 'fin-banking',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    PaginatorComponent,
    StatusBadgeComponent,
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
      heading="Banking"
      [trail]="['Banking']"
      subheading="Balances are read from the ledger account each bank account posts through."
    >
      <div headerActions class="fin-actions">
        @if (canEdit()) {
          <a class="fin-btn" [routerLink]="transactionNewRoute">
            <fin-icon name="plus" [size]="15" /> Record movement
          </a>
        }
        @if (canApprove()) {
          <a class="fin-btn fin-btn--primary" [routerLink]="accountNewRoute">
            <fin-icon name="plus" [size]="15" /> New bank account
          </a>
        }
      </div>
    </fin-page-header>

    <fin-panel title="Bank accounts" [flush]="true">
      @if (loadingAccounts()) {
        <fin-loading-state message="Loading bank accounts..." />
      } @else if (accounts().length === 0) {
        <fin-empty-state
          title="No bank accounts yet"
          message="Create one and link it to a cash-at-bank ledger account."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Account</th>
                <th scope="col">Bank</th>
                <th scope="col">Number</th>
                <th scope="col">Ledger account</th>
                <th scope="col" class="fin-numeric">Balance</th>
                <th scope="col">Status</th>
                <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (account of accounts(); track account.id) {
                <tr>
                  <td>{{ account.accountName }}</td>
                  <td class="fin-muted">{{ account.bankName }}</td>
                  <td class="fin-mono">{{ account.accountNumber }}</td>
                  <td class="fin-mono">{{ account.ledgerAccountCode }}</td>
                  <td class="fin-numeric">{{ account.balance | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="account.isActive ? 'Active' : 'Inactive'"
                      [toneOverride]="account.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td>
                    <div class="fin-table__actions">
                      @if (canApprove()) {
                        <a class="fin-btn fin-btn--sm" [routerLink]="accountEditRoute(account.id)">Edit</a>
                        <button
                          type="button"
                          class="fin-btn fin-btn--sm"
                          [class.fin-btn--danger]="account.isActive"
                          (click)="toggleAccount(account)"
                        >
                          {{ account.isActive ? 'Deactivate' : 'Activate' }}
                        </button>
                      }
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }
    </fin-panel>

    <fin-panel title="Cash movements" description="Deposits, withdrawals and transfers" [flush]="true">
      <div class="fin-filters fin-filters--padded">
        <div class="fin-field">
          <label for="bankAccount">Bank account</label>
          <select id="bankAccount" class="fin-select" [(ngModel)]="bankAccountId" (change)="loadTransactions()">
            <option [ngValue]="null">All accounts</option>
            @for (account of accounts(); track account.id) {
              <option [ngValue]="account.id">{{ account.accountName }}</option>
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
        <button type="button" class="fin-btn" (click)="loadTransactions()">Apply</button>
      </div>

      @if (loadingTransactions()) {
        <fin-loading-state message="Loading movements..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="loadTransactions()" />
      } @else if (transactions().items.length === 0) {
        <fin-empty-state
          title="No movements match these filters"
          message="Record a deposit, a withdrawal or a transfer."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Date</th>
                <th scope="col">Account</th>
                <th scope="col">Type</th>
                <th scope="col">Description</th>
                <th scope="col">Counterpart</th>
                <th scope="col" class="fin-numeric">Amount</th>
                <th scope="col">Status</th>
                <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (movement of transactions().items; track movement.id) {
                <tr>
                  <td>{{ movement.transactionDate | finDate }}</td>
                  <td>{{ movement.bankAccountName }}</td>
                  <td>{{ typeLabel(movement.transactionType) }}</td>
                  <td>{{ movement.description }}</td>
                  <td class="fin-muted">
                    @if (movement.counterBankAccountName) {
                      {{ movement.counterBankAccountName }}
                    } @else if (movement.counterAccountCode) {
                      {{ movement.counterAccountCode }} - {{ movement.counterAccountName }}
                    } @else {
                      -
                    }
                  </td>
                  <td class="fin-numeric">{{ movement.signedAmount | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="movement.status === 0 ? 'Posted' : 'Voided'"
                      [toneOverride]="movement.status === 0 ? 'success' : 'error'"
                    />
                  </td>
                  <td>
                    <div class="fin-table__actions">
                      @if (canVoid(movement)) {
                        <button
                          type="button"
                          class="fin-btn fin-btn--sm fin-btn--danger"
                          (click)="voidMovement(movement)"
                        >
                          Void
                        </button>
                      }
                    </div>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <fin-paginator
          [page]="transactions().page"
          [pageSize]="transactions().pageSize"
          [totalCount]="transactions().totalCount"
          [totalPages]="transactions().totalPages"
          (pageChange)="goToPage($event)"
          (pageSizeChange)="changePageSize($event)"
        />
      }
    </fin-panel>
  `,
  styles: [
    `
      :host {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.5rem;
      }

      .fin-filters--padded {
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
        margin-bottom: 0;
      }
    `,
  ],
})
export class BankingComponent {
  private readonly bankAccountService = inject(BankAccountService);
  private readonly bankTransactionService = inject(BankTransactionService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly accounts = signal<BankAccountListItem[]>([]);
  protected readonly transactions = signal<PagedResult<BankTransaction>>(emptyPage<BankTransaction>());
  protected readonly loadingAccounts = signal(true);
  protected readonly loadingTransactions = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly accountNewRoute = AppRoutes.bankAccountNew;
  protected readonly transactionNewRoute = AppRoutes.bankTransactionNew;
  protected readonly canEdit = this.auth.canEnterTransactions;
  protected readonly canApprove = this.auth.canApprove;

  protected bankAccountId: number | null = null;
  protected fromDate = '';
  protected toDate = '';

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.loadAccounts();
    this.loadTransactions();
  }

  protected loadAccounts(): void {
    this.loadingAccounts.set(true);

    this.bankAccountService.list({ page: 1, pageSize: 100 }).subscribe({
      next: (result) => {
        this.accounts.set(result.items);
        this.loadingAccounts.set(false);
      },
      error: () => {
        this.accounts.set([]);
        this.loadingAccounts.set(false);
      },
    });
  }

  protected loadTransactions(): void {
    this.loadingTransactions.set(true);
    this.failure.set(null);

    this.bankTransactionService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        bankAccountId: this.bankAccountId,
        fromDate: this.fromDate,
        toDate: this.toDate,
      })
      .subscribe({
        next: (result) => {
          this.transactions.set(result);
          this.loadingTransactions.set(false);
        },
        error: (error: ProblemDetails) => {
          this.failure.set(error.title);
          this.loadingTransactions.set(false);
        },
      });
  }

  protected goToPage(page: number): void {
    this.currentPage = page;
    this.loadTransactions();
  }

  protected changePageSize(pageSize: number): void {
    this.currentPageSize = pageSize;
    this.currentPage = 1;
    this.loadTransactions();
  }

  protected typeLabel(type: BankTransactionType): string {
    return bankTransactionTypeLabels[type];
  }

  protected accountEditRoute(id: number): string {
    return AppRoutes.bankAccountEdit(id);
  }

  protected canVoid(movement: BankTransaction): boolean {
    return movement.status === PostingStatus.Posted && this.auth.canApprove();
  }

  protected async toggleAccount(account: BankAccountListItem): Promise<void> {
    if (account.isActive) {
      const confirmed = await this.confirmService.askDestructive(
        `Deactivate ${account.accountName}?`,
        'It can no longer be selected on new receipts, payments or movements.',
        'An account that already carries posted movements cannot be deactivated.',
      );

      if (!confirmed) {
        return;
      }
    }

    this.bankAccountService.setActive(account.id, !account.isActive).subscribe({
      next: () => {
        this.notifications.success(
          `${account.accountName} ${account.isActive ? 'deactivated' : 'activated'}.`,
        );
        this.loadAccounts();
      },
      error: () => undefined,
    });
  }

  protected async voidMovement(movement: BankTransaction): Promise<void> {
    const result = await this.confirmService.ask({
      title: 'Void this movement?',
      message: `A reversing journal is posted, undoing ${movement.amount.toFixed(2)} on ${movement.bankAccountName}.`,
      warning: 'This cannot be undone.',
      severity: 'danger',
      confirmLabel: 'Void movement',
      requireReason: true,
      reasonLabel: 'Reason for voiding',
      requireDate: true,
      dateLabel: 'Reversal date',
      defaultDate: movement.transactionDate.slice(0, 10),
    });

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.bankTransactionService
      .void(movement.id, {
        reason: result.reason,
        reversalDate: result.date ?? null,
        rowVersion: movement.rowVersion,
      })
      .subscribe({
        next: () => {
          this.notifications.success('Movement voided.');
          this.loadAccounts();
          this.loadTransactions();
        },
        error: () => undefined,
      });
  }
}
