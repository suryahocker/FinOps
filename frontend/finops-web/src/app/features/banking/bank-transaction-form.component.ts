import { ChangeDetectionStrategy, Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { AccountType, BankTransactionType } from '@core/models/enums';
import { LookupItem } from '@core/models/lookup-item';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { LoadingStateComponent } from '@shared/components/state-views.component';

import { AccountService } from '../accounting/account.service';
import { BankAccountService, BankTransactionService } from '../shared-finance/banking.service';

/**
 * Records a cash movement. A deposit or withdrawal needs a ledger counterpart; a transfer needs a
 * second bank account, which is why the two go to different endpoints.
 */
@Component({
  selector: 'fin-bank-transaction-form',
  standalone: true,
  imports: [
    FormsModule,
    PanelComponent,
    PageHeaderComponent,
    FieldErrorsComponent,
    LoadingStateComponent,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="Record cash movement"
      [trail]="['Banking', 'Record movement']"
      subheading="The movement posts to the ledger as soon as it is recorded."
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <fin-panel title="Movement">
        <div class="fin-form-grid">
          <div class="fin-field">
            <label for="movementType">Type</label>
            <select id="movementType" class="fin-select" [(ngModel)]="movementType">
              <option [ngValue]="1">Deposit</option>
              <option [ngValue]="2">Withdrawal</option>
              <option [ngValue]="3">Transfer between accounts</option>
            </select>
          </div>

          <div class="fin-field">
            <label for="bankAccountId">{{ isTransfer() ? 'From account' : 'Bank account' }}</label>
            <select id="bankAccountId" class="fin-select" [(ngModel)]="bankAccountId">
              <option [ngValue]="0" disabled>Select a bank account</option>
              @for (account of bankAccounts(); track account.id) {
                <option [ngValue]="account.id">{{ account.name }}</option>
              }
            </select>
            <fin-field-errors [problem]="problem()" field="bankAccountId" />
            <fin-field-errors [problem]="problem()" field="fromBankAccountId" />
          </div>

          @if (isTransfer()) {
            <div class="fin-field">
              <label for="toBankAccountId">To account</label>
              <select id="toBankAccountId" class="fin-select" [(ngModel)]="toBankAccountId">
                <option [ngValue]="0" disabled>Select a bank account</option>
                @for (account of bankAccounts(); track account.id) {
                  <option [ngValue]="account.id">{{ account.name }}</option>
                }
              </select>
              <fin-field-errors [problem]="problem()" field="toBankAccountId" />
            </div>
          } @else {
            <div class="fin-field">
              <label for="counterAccountId">Counterpart ledger account</label>
              <select id="counterAccountId" class="fin-select" [(ngModel)]="counterAccountId">
                <option [ngValue]="0" disabled>Select an account</option>
                @for (account of ledgerAccounts(); track account.id) {
                  <option [ngValue]="account.id">{{ account.code }} - {{ account.name }}</option>
                }
              </select>
              <p class="fin-field__hint">The other side of the entry: income, an expense, or equity.</p>
              <fin-field-errors [problem]="problem()" field="counterAccountId" />
            </div>
          }

          <div class="fin-field">
            <label for="transactionDate">Date</label>
            <input id="transactionDate" class="fin-input" type="date" [(ngModel)]="transactionDate" />
            <fin-field-errors [problem]="problem()" field="transactionDate" />
          </div>
          <div class="fin-field">
            <label for="amount">Amount</label>
            <input
              id="amount"
              class="fin-input fin-input--numeric"
              type="number"
              step="0.01"
              min="0.01"
              [(ngModel)]="amount"
            />
            <fin-field-errors [problem]="problem()" field="amount" />
          </div>
          <div class="fin-field">
            <label for="description">Description</label>
            <input id="description" class="fin-input" [(ngModel)]="description" maxlength="500" />
            <fin-field-errors [problem]="problem()" field="description" />
          </div>
          <div class="fin-field">
            <label for="reference">Reference</label>
            <input id="reference" class="fin-input" [(ngModel)]="reference" maxlength="50" />
          </div>
        </div>

        <div class="fin-form-actions">
          <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
          <button type="button" class="fin-btn fin-btn--primary" [disabled]="busy()" (click)="save()">
            Record and post
          </button>
        </div>
      </fin-panel>
    }
  `,
})
export class BankTransactionFormComponent implements OnInit {
  private readonly bankTransactionService = inject(BankTransactionService);
  private readonly bankAccountService = inject(BankAccountService);
  private readonly accountService = inject(AccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly bankAccounts = signal<LookupItem[]>([]);
  protected readonly ledgerAccounts = signal<LookupItem[]>([]);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);

  protected movementType: BankTransactionType = BankTransactionType.Deposit;
  protected bankAccountId = 0;
  protected toBankAccountId = 0;
  protected counterAccountId = 0;
  protected transactionDate = new Date().toISOString().slice(0, 10);
  protected amount = 0;
  protected description = '';
  protected reference = '';

  ngOnInit(): void {
    this.bankAccountService.lookup('').subscribe({
      next: (accounts) => this.bankAccounts.set(accounts),
      error: () => this.bankAccounts.set([]),
    });

    // Any account can be the counterpart, so the full active list is offered.
    this.accountService.lookup('').subscribe({
      next: (accounts) => {
        this.ledgerAccounts.set(accounts);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.notifications.error('The chart of accounts could not be loaded.');
      },
    });
  }

  protected isTransfer(): boolean {
    return Number(this.movementType) === BankTransactionType.Transfer;
  }

  protected save(): void {
    this.problem.set(null);

    if (this.bankAccountId === 0 || (Number(this.amount) || 0) <= 0 || !this.description.trim()) {
      this.notifications.warn('Choose an account, and enter an amount and a description.');
      return;
    }

    this.busy.set(true);

    if (this.isTransfer()) {
      if (this.toBankAccountId === 0 || this.toBankAccountId === this.bankAccountId) {
        this.busy.set(false);
        this.notifications.warn('A transfer must move cash between two different bank accounts.');
        return;
      }

      this.bankTransactionService
        .recordTransfer({
          fromBankAccountId: this.bankAccountId,
          toBankAccountId: this.toBankAccountId,
          transactionDate: this.transactionDate,
          amount: Number(this.amount),
          description: this.description.trim(),
          reference: this.reference.trim() || null,
        })
        .subscribe({
          next: () => this.onSaved('Transfer recorded and posted.'),
          error: (error: ProblemDetails) => this.onFailed(error),
        });

      return;
    }

    if (this.counterAccountId === 0) {
      this.busy.set(false);
      this.notifications.warn('Choose the ledger account on the other side of the movement.');
      return;
    }

    this.bankTransactionService
      .recordMovement({
        bankAccountId: this.bankAccountId,
        transactionDate: this.transactionDate,
        transactionType: Number(this.movementType),
        amount: Number(this.amount),
        description: this.description.trim(),
        reference: this.reference.trim() || null,
        counterAccountId: this.counterAccountId,
      })
      .subscribe({
        next: () => this.onSaved('Movement recorded and posted.'),
        error: (error: ProblemDetails) => this.onFailed(error),
      });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.banking);
  }

  private onSaved(message: string): void {
    this.busy.set(false);
    this.notifications.success(message);
    void this.router.navigateByUrl(AppRoutes.banking);
  }

  private onFailed(error: ProblemDetails): void {
    this.busy.set(false);
    this.problem.set(error);
  }
}
