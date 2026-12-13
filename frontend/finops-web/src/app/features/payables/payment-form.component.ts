import { ChangeDetectionStrategy, Component, OnInit, computed, inject, input, signal } from '@angular/core';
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
import { OpenDocument, PaymentAllocationRequest } from '../shared-finance/finance.models';
import { VendorService } from '../shared-finance/party.service';
import { PaymentService } from '../shared-finance/settlement.service';

/** One row of the allocation grid: an open bill and how much of this payment settles it. */
interface AllocationRow {
  document: OpenDocument;
  amount: number;
}

@Component({
  selector: 'fin-payment-form',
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
      [heading]="isEdit() ? 'Edit payment ' + paymentNumber() : 'New payment'"
      [trail]="['Payments', isEdit() ? 'Edit' : 'New']"
      subheading="The payment total is the sum of the bills it settles. Saving keeps it a draft."
    />

    @if (loading()) {
      <fin-loading-state />
    } @else {
      <fin-panel title="Payment details">
        <div class="fin-form-grid">
          <div class="fin-field">
            <label for="vendorId">Vendor</label>
            <select
              id="vendorId"
              class="fin-select"
              [(ngModel)]="vendorId"
              [disabled]="isEdit()"
              (change)="onVendorChange()"
            >
              <option [ngValue]="0" disabled>Select a vendor</option>
              @for (vendor of vendors(); track vendor.id) {
                <option [ngValue]="vendor.id">{{ vendor.code }} - {{ vendor.name }}</option>
              }
            </select>
            <fin-field-errors [problem]="problem()" field="vendorId" />
          </div>
          <div class="fin-field">
            <label for="paymentDate">Payment date</label>
            <input id="paymentDate" class="fin-input" type="date" [(ngModel)]="paymentDate" />
            <fin-field-errors [problem]="problem()" field="paymentDate" />
          </div>
          <div class="fin-field">
            <label for="bankAccountId">Pay from</label>
            <select id="bankAccountId" class="fin-select" [(ngModel)]="bankAccountId">
              <option [ngValue]="0" disabled>Select a bank account</option>
              @for (account of bankAccounts(); track account.id) {
                <option [ngValue]="account.id">{{ account.name }}</option>
              }
            </select>
            <fin-field-errors [problem]="problem()" field="bankAccountId" />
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

      <fin-panel title="Bills to settle" [flush]="true">
        <span panelActions class="fin-total">Payment total {{ allocatedTotal() | finMoney }}</span>

        @if (loadingBills()) {
          <fin-loading-state message="Loading open bills..." />
        } @else if (vendorId === 0) {
          <fin-empty-state title="Choose a vendor" message="Their outstanding bills will appear here." />
        } @else if (allocationRows().length === 0) {
          <fin-empty-state
            title="No outstanding bills"
            message="This vendor has nothing to pay. Receive a bill first."
          />
        } @else {
          <div class="fin-table-wrap">
            <table class="fin-table">
              <thead>
                <tr>
                  <th scope="col">Bill</th>
                  <th scope="col">Date</th>
                  <th scope="col">Due</th>
                  <th scope="col" class="fin-numeric">Outstanding</th>
                  <th scope="col" class="fin-numeric">Pay</th>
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
                        [attr.aria-label]="'Amount to pay on ' + row.document.documentNumber"
                      />
                    </td>
                    <td>
                      <button type="button" class="fin-btn fin-btn--sm" (click)="payFull(row)">Full</button>
                    </td>
                  </tr>
                }
              </tbody>
            </table>
          </div>
        }

        <fin-field-errors [problem]="problem()" field="allocations" />
      </fin-panel>

      <div class="fin-form-actions">
        <button type="button" class="fin-btn" (click)="cancel()">Cancel</button>
        <button
          type="button"
          class="fin-btn fin-btn--primary"
          [disabled]="busy() || allocatedTotal() <= 0"
          (click)="save()"
        >
          Save draft
        </button>
      </div>
    }
  `,
  styles: [
    `
      :host {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-total {
        font-size: 0.8125rem;
        font-variant-numeric: tabular-nums;
        font-weight: 600;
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
    `,
  ],
})
export class PaymentFormComponent implements OnInit {
  private readonly paymentService = inject(PaymentService);
  private readonly vendorService = inject(VendorService);
  private readonly bankAccountService = inject(BankAccountService);
  private readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly id = input<string>();

  protected readonly vendors = signal<LookupItem[]>([]);
  protected readonly bankAccounts = signal<LookupItem[]>([]);
  protected readonly allocationRows = signal<AllocationRow[]>([]);
  protected readonly loading = signal(true);
  protected readonly loadingBills = signal(false);
  protected readonly busy = signal(false);
  protected readonly problem = signal<ProblemDetails | null>(null);
  protected readonly paymentNumber = signal('');

  private readonly rowVersion = signal<string | null>(null);

  protected vendorId = 0;
  protected bankAccountId = 0;
  protected paymentDate = new Date().toISOString().slice(0, 10);
  protected reference = '';
  protected notes = '';

  protected readonly isEdit = computed(() => Boolean(this.id()));

  protected readonly allocatedTotal = computed(() => {
    const total = this.allocationRows().reduce((sum, row) => sum + (Number(row.amount) || 0), 0);

    return Math.round(total * 100) / 100;
  });

  ngOnInit(): void {
    this.vendorService.lookup('').subscribe({
      next: (vendors) => this.vendors.set(vendors),
      error: () => this.vendors.set([]),
    });

    this.bankAccountService.lookup('').subscribe({
      next: (accounts) => this.bankAccounts.set(accounts),
      error: () => this.bankAccounts.set([]),
    });

    const paymentId = Number(this.id());
    if (!Number.isNaN(paymentId) && paymentId > 0) {
      this.loadExisting(paymentId);
      return;
    }

    this.loading.set(false);
  }

  protected onVendorChange(): void {
    this.allocationRows.set([]);

    if (this.vendorId === 0) {
      return;
    }

    this.loadOpenBills(this.vendorId, new Map<number, number>());
  }

  /** Clamped to what the bill still owes, so the server's limit is never the first feedback. */
  protected setAmount(row: AllocationRow, value: number): void {
    const requested = Number(value) || 0;
    const clamped = Math.min(Math.max(requested, 0), row.document.outstandingAmount);

    this.allocationRows.update((rows) =>
      rows.map((candidate) =>
        candidate.document.id === row.document.id ? { ...candidate, amount: clamped } : candidate,
      ),
    );
  }

  protected payFull(row: AllocationRow): void {
    this.setAmount(row, row.document.outstandingAmount);
  }

  protected save(): void {
    this.problem.set(null);

    if (this.vendorId === 0 || this.bankAccountId === 0) {
      this.notifications.warn('Choose a vendor and the bank account to pay from.');
      return;
    }

    const allocations: PaymentAllocationRequest[] = this.allocationRows()
      .filter((row) => (Number(row.amount) || 0) > 0)
      .map((row) => ({ vendorBillId: row.document.id, amount: Number(row.amount) }));

    if (allocations.length === 0) {
      this.notifications.warn('Enter an amount against at least one bill.');
      return;
    }

    this.busy.set(true);
    const paymentId = Number(this.id());
    const request = {
      vendorId: this.vendorId,
      paymentDate: this.paymentDate,
      bankAccountId: this.bankAccountId,
      reference: this.reference.trim() || null,
      notes: this.notes.trim() || null,
      rowVersion: this.rowVersion(),
      allocations,
    };

    const save$ =
      this.isEdit() && paymentId > 0
        ? this.paymentService.update(paymentId, request)
        : this.paymentService.create(request);

    save$.subscribe({
      next: (payment) => {
        this.busy.set(false);
        this.notifications.success(`Payment ${payment.paymentNumber} saved as draft.`);
        void this.router.navigateByUrl(AppRoutes.paymentDetail(payment.id));
      },
      error: (error: ProblemDetails) => {
        this.busy.set(false);
        this.problem.set(error);
      },
    });
  }

  protected cancel(): void {
    void this.router.navigateByUrl(AppRoutes.payments);
  }

  private loadExisting(paymentId: number): void {
    this.paymentService.get(paymentId).subscribe({
      next: (payment) => {
        this.paymentNumber.set(payment.paymentNumber);
        this.rowVersion.set(payment.rowVersion);
        this.vendorId = payment.vendorId;
        this.bankAccountId = payment.bankAccountId;
        this.paymentDate = payment.paymentDate.slice(0, 10);
        this.reference = payment.reference ?? '';
        this.notes = payment.notes ?? '';

        // The existing allocations are pre-filled on top of the vendor's open bills.
        const existing = new Map<number, number>(
          payment.allocations.map((allocation) => [allocation.vendorBillId, allocation.allocatedAmount]),
        );

        this.loadOpenBills(payment.vendorId, existing);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        void this.router.navigateByUrl(AppRoutes.payments);
      },
    });
  }

  private loadOpenBills(vendorId: number, existing: Map<number, number>): void {
    this.loadingBills.set(true);

    this.vendorService.openBills(vendorId).subscribe({
      next: (documents) => {
        this.allocationRows.set(
          documents.map((document) => ({
            document,
            amount: existing.get(document.id) ?? 0,
          })),
        );
        this.loadingBills.set(false);
      },
      error: () => {
        this.allocationRows.set([]);
        this.loadingBills.set(false);
      },
    });
  }
}
