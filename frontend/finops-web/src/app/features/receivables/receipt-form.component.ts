import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';

import { AppRoutes } from '@core/constants/app-routes';
import { LookupItem } from '@core/models/lookup-item';
import { ProblemDetails } from '@core/models/problem-details';
import { NotificationService } from '@core/services/notification.service';
import { FieldErrorsComponent } from '@shared/components/field-errors.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { EmptyStateComponent, LoadingStateComponent } from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { BankAccountService } from '../shared-finance/banking.service';
import { OpenDocument, ReceiptAllocationRequest } from '../shared-finance/finance.models';
import { CustomerService } from '../shared-finance/party.service';
import { ReceiptService } from '../shared-finance/settlement.service';

/** One row of the allocation grid: an open invoice and how much of this receipt applies to it. */
interface AllocationRow {
  document: OpenDocument;
  amount: number;
}

@Component({
  selector: 'fin-receipt-form',
  standalone: true,
  imports: [
    FormsModule,
    PanelComponent,
    PageHeaderComponent,
    FieldErrorsComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    MoneyPipe,
    AccountingDatePipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="Record receipt"
      [trail]="['Receipts', 'Record']"
      subheading="Recording a receipt posts it immediately: debit the bank account, credit Accounts Receivable."
    />

    <fin-panel title="Receipt details">
      <div class="fin-form-grid">
        <div class="fin-field">
          <label for="customerId">Customer</label>
          <select id="customerId" class="fin-select" [(ngModel)]="customerId" (change)="onCustomerChange()">
            <option [ngValue]="0" disabled>Select a customer</option>
            @for (customer of customers(); track customer.id) {
              <option [ngValue]="customer.id">{{ customer.code }} - {{ customer.name }}</option>
            }
          </select>
          <fin-field-errors [problem]="problem()" field="customerId" />
        </div>
        <div class="fin-field">
          <label for="receiptDate">Receipt date</label>
          <input id="receiptDate" class="fin-input" type="date" [(ngModel)]="receiptDate" />
          <fin-field-errors [problem]="problem()" field="receiptDate" />
        </div>
        <div class="fin-field">
          <label for="bankAccountId">Bank account</label>
          <select id="bankAccountId" class="fin-select" [(ngModel)]="bankAccountId">
            <option [ngValue]="0" disabled>Select a bank account</option>
            @for (account of bankAccounts(); track account.id) {
              <option [ngValue]="account.id">{{ account.name }}</option>
            }
          </select>
          <fin-field-errors [problem]="problem()" field="bankAccountId" />
        </div>
        <div class="fin-field">
          <label for="amount">Amount received</label>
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
          <label for="reference">Reference</label>
          <input id="reference" class="fin-input" [(ngModel)]="reference" maxlength="50" />
        </div>
        <div class="fin-field">
          <label for="notes">Notes</label>
          <input id="notes" class="fin-input" [(ngModel)]="notes" maxlength="500" />
        </div>
      </div>
    </fin-panel>

    <fin-panel
      title="Apply to invoices"
      description="Optional. Unapplied cash can be matched to invoices later."
      [flush]="true"
    >
      <span panelActions class="fin-apply-summary" [class.fin-apply-summary--over]="isOverApplied()">
        Applied {{ appliedTotal() | finMoney }} of {{ (amount || 0) | finMoney }}
      </span>

      @if (loadingInvoices()) {
        <fin-loading-state message="Loading open invoices..." />
      } @else if (customerId === 0) {
        <fin-empty-state title="Choose a customer" message="Their open invoices will appear here." />
      } @else if (allocationRows().length === 0) {
        <fin-empty-state
          title="No open invoices"
          message="This customer has nothing outstanding, so the receipt will be recorded as unapplied cash."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Invoice</th>
                <th scope="col">Date</th>
                <th scope="col">Due</th>
                <th scope="col" class="fin-numeric">Outstanding</th>
                <th scope="col" class="fin-numeric">Apply</th>
                <th scope="col"></th>
              </tr>
            </thead>
            <tbody>
              @for (row of allocationRows(); track row.document.id) {
                <tr>
                  <td class="fin-mono">{{ row.document.documentNumber }}</td>
                  <td>{{ row.document.documentDate | finDate }}</td>
                  <td>
                    {{ row.document.dueDate | finDate }}
                    @if (row.document.isOverdue) {
                      <span class="fin-overdue">overdue</span>
                    }
                  </td>
                  <td class="fin-numeric">{{ row.document.outstandingAmount | finMoney }}</td>
                  <td>
                    <input
                      class="fin-input fin-input--numeric"
                      type="number"
                      step="0.01"
                      min="0"
                      [max]="row.document.outstandingAmount"
                      [ngModel]="row.amount"
                      (ngModelChange)="setAmount(row, $event)"
                      [attr.aria-label]="'Amount to apply to ' + row.document.documentNumber"
                    />
                  </td>
                  <td>
                    <button type="button" class="fin-btn fin-btn--sm" (click)="applyFull(row)">Full</button>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      }

      <fin-field-errors [problem]="problem()" field="allocations" />
    </fin-panel>

    @if (isOverApplied()) {
      <p class="fin-warning" role="alert">
        The applied amounts add up to more than the receipt. Reduce them before saving.
      </p>
    }

    <div class="fin-form-actions">
      <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
      <button
        type="button"
        class="fin-btn fin-btn--primary"
        [disabled]="busy() || isOverApplied()"
        (click)="save()"
      >
        Record and post
      </button>
    </div>
  `,
  styles: [
    `
      :host {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-apply-summary {
        font-size: 0.8125rem;
        font-variant-numeric: tabular-nums;
        font-weight: 600;
      }

      .fin-apply-summary--over {
        color: var(--error);
      }

      .fin-overdue {
        margin-left: 0.375rem;
        padding: 0.0625rem 0.3125rem;
        border-radius: var(--radius-pill);
        background: rgb(220 38 38 / 10%);
        color: var(--error);
        font-size: 0.625rem;
        text-transform: uppercase;
      }

      .fin-table td .fin-input {
        min-width: 6rem;
        padding: 0.375rem 0.5rem;
      }

      .fin-warning {
        margin: 0;
        padding: 0.625rem 0.875rem;
        border: 1px solid rgb(220 38 38 / 25%);
        border-radius: var(--radius-sm);
        background: rgb(220 38 38 / 8%);
        color: var(--error);
        font-size: 0.8125rem;
      }
    `,
  ],
})
export class ReceiptFormComponent {
  private readonly receiptService = inject(ReceiptService);
  private readonly customerService = inject(CustomerService);
  private readonly bankAccountService = inject(BankAccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  protected readonly customers = signal<LookupItem[]>([]);
  protected readonly bankAccounts = signal<LookupItem[]>([]);
  protected readonly allocationRows = signal<AllocationRow[]>([]);
  protected readonly loadingInvoices = signal(false);
  protected readonly busy = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);

  protected customerId = 0;
  protected bankAccountId = 0;
  protected receiptDate = new Date().toISOString().slice(0, 10);
  protected amount = 0;
  protected reference = '';
  protected notes = '';

  protected readonly appliedTotal = computed(() => {
    const total = this.allocationRows().reduce((sum, row) => sum + (Number(row.amount) || 0), 0);

    return Math.round(total * 100) / 100;
  });

  protected readonly isOverApplied = computed(() => this.appliedTotal() > (Number(this.amount) || 0));

  constructor() {
    this.customerService.lookup('').subscribe({
      next: (customers) => this.customers.set(customers),
      error: () => this.customers.set([]),
    });

    this.bankAccountService.lookup('').subscribe({
      next: (accounts) => this.bankAccounts.set(accounts),
      error: () => this.bankAccounts.set([]),
    });
  }

  protected onCustomerChange(): void {
    this.allocationRows.set([]);

    if (this.customerId === 0) {
      return;
    }

    this.loadingInvoices.set(true);
    this.customerService.openInvoices(this.customerId).subscribe({
      next: (documents) => {
        this.allocationRows.set(documents.map((document) => ({ document, amount: 0 })));
        this.loadingInvoices.set(false);
      },
      error: () => {
        this.allocationRows.set([]);
        this.loadingInvoices.set(false);
      },
    });
  }

  /** Clamped to what the invoice still owes, so the server's limit is never the first feedback. */
  protected setAmount(row: AllocationRow, value: number): void {
    const requested = Number(value) || 0;
    const clamped = Math.min(Math.max(requested, 0), row.document.outstandingAmount);

    this.allocationRows.update((rows) =>
      rows.map((candidate) => (candidate.document.id === row.document.id ? { ...candidate, amount: clamped } : candidate)),
    );
  }

  protected applyFull(row: AllocationRow): void {
    const remaining = Math.max((Number(this.amount) || 0) - this.appliedTotal() + (Number(row.amount) || 0), 0);

    this.setAmount(row, Math.min(row.document.outstandingAmount, remaining));
  }

  protected save(): void {
    this.problem.set(null);

    if (this.customerId === 0 || this.bankAccountId === 0 || (Number(this.amount) || 0) <= 0) {
      this.notifications.warn('Choose a customer and a bank account, and enter an amount.');
      return;
    }

    const allocations: ReceiptAllocationRequest[] = this.allocationRows()
      .filter((row) => (Number(row.amount) || 0) > 0)
      .map((row) => ({ customerInvoiceId: row.document.id, amount: Number(row.amount) }));

    this.busy.set(true);

    this.receiptService
      .record({
        customerId: this.customerId,
        receiptDate: this.receiptDate,
        bankAccountId: this.bankAccountId,
        amount: Number(this.amount),
        reference: this.reference.trim() || null,
        notes: this.notes.trim() || null,
        allocations,
      })
      .subscribe({
        next: (receipt) => {
          this.busy.set(false);
          this.notifications.success(`Receipt ${receipt.receiptNumber} recorded and posted.`);
          void this.router.navigateByUrl(AppRoutes.receiptDetail(receipt.id));
        },
        error: (error: ProblemDetails) => {
          this.busy.set(false);
          this.problem.set(error);
        },
      });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.receipts);
  }
}
