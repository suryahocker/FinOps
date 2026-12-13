import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { PostingStatus, postingStatusLabels } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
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
import { TimestampPipe } from '@shared/pipes/timestamp.pipe';

import { OpenDocument, ReceiptDetail } from '../shared-finance/finance.models';
import { CustomerService } from '../shared-finance/party.service';
import { ReceiptService } from '../shared-finance/settlement.service';

@Component({
  selector: 'fin-receipt-detail',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    StatusBadgeComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    MoneyPipe,
    AccountingDatePipe,
    TimestampPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let receipt = document();

    @if (loading()) {
      <fin-loading-state />
    } @else if (failure()) {
      <fin-error-state [message]="failure()!" (retry)="load()" />
    } @else if (receipt) {
      <fin-page-header
        [heading]="receipt.receiptNumber"
        [trail]="['Receipts', receipt.receiptNumber]"
        [subheading]="receipt.customerCode + ' - ' + receipt.customerName"
      >
        <div headerActions class="fin-actions">
          <fin-status-badge
            [text]="statusLabel(receipt.status)"
            [toneOverride]="receipt.status === 0 ? 'success' : 'error'"
          />
          @if (canVoid(receipt)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="voidReceipt(receipt)">
              Void
            </button>
          }
        </div>
      </fin-page-header>

      @if (receipt.voidReason) {
        <p class="fin-notice fin-notice--warn">Voided: {{ receipt.voidReason }}</p>
      }

      <div class="fin-detail">
        <fin-panel title="Applied to invoices" [flush]="true">
          @if (receipt.allocations.length === 0) {
            <fin-empty-state
              title="Nothing applied yet"
              message="This cash is unapplied. Match it to an invoice below."
            />
          } @else {
            <div class="fin-table-wrap">
              <table class="fin-table fin-table--total">
                <thead>
                  <tr>
                    <th scope="col">Invoice</th>
                    <th scope="col">Date</th>
                    <th scope="col">Due</th>
                    <th scope="col" class="fin-numeric">Invoice total</th>
                    <th scope="col" class="fin-numeric">Applied</th>
                    <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
                  </tr>
                </thead>
                <tbody>
                  @for (allocation of receipt.allocations; track allocation.id) {
                    <tr>
                      <td class="fin-mono">
                        <a [routerLink]="invoiceRoute(allocation.customerInvoiceId)">
                          {{ allocation.invoiceNumber }}
                        </a>
                      </td>
                      <td>{{ allocation.invoiceDate | finDate }}</td>
                      <td>{{ allocation.dueDate | finDate }}</td>
                      <td class="fin-numeric">{{ allocation.invoiceTotal | finMoney }}</td>
                      <td class="fin-numeric">{{ allocation.allocatedAmount | finMoney }}</td>
                      <td>
                        @if (canAllocate(receipt)) {
                          <button
                            type="button"
                            class="fin-btn fin-btn--sm fin-btn--danger"
                            (click)="release(receipt, allocation.id, allocation.invoiceNumber)"
                          >
                            Release
                          </button>
                        }
                      </td>
                    </tr>
                  }
                </tbody>
                <tfoot>
                  <tr>
                    <td colspan="4">Applied</td>
                    <td class="fin-numeric">{{ receipt.allocatedAmount | finMoney }}</td>
                    <td></td>
                  </tr>
                </tfoot>
              </table>
            </div>
          }
        </fin-panel>

        <div class="fin-detail__side">
          <fin-panel title="Receipt">
            <dl class="fin-dl">
              <dt>Amount</dt>
              <dd>{{ receipt.amount | finMoney }}</dd>
              <dt>Applied</dt>
              <dd>{{ receipt.allocatedAmount | finMoney }}</dd>
              <dt>Unapplied</dt>
              <dd><strong>{{ receipt.unallocatedAmount | finMoney }}</strong></dd>
              <dt>Date</dt>
              <dd>{{ receipt.receiptDate | finDate }}</dd>
              <dt>Bank account</dt>
              <dd>{{ receipt.bankAccountName }}</dd>
              <dt>Reference</dt>
              <dd>{{ receipt.reference ?? '-' }}</dd>
              <dt>Journal</dt>
              <dd>
                @if (receipt.journalId) {
                  <a [routerLink]="journalRoute(receipt.journalId)">{{ receipt.journalNumber }}</a>
                } @else {
                  <span class="fin-muted">Not posted</span>
                }
              </dd>
              <dt>Recorded</dt>
              <dd>
                {{ receipt.createdByName ?? '-' }}<br />
                <span class="fin-muted">{{ receipt.createdAtUtc | finTimestamp }}</span>
              </dd>
            </dl>
          </fin-panel>

          @if (canAllocate(receipt) && receipt.unallocatedAmount > 0) {
            <fin-panel title="Apply unapplied cash" description="Match the remainder to an open invoice.">
              @if (openInvoices().length === 0) {
                <p class="fin-muted">This customer has no other outstanding invoices.</p>
              } @else {
                <div class="fin-apply">
                  <div class="fin-field">
                    <label for="applyInvoice">Invoice</label>
                    <select id="applyInvoice" class="fin-select" [(ngModel)]="selectedInvoiceId">
                      <option [ngValue]="0" disabled>Select an invoice</option>
                      @for (invoice of openInvoices(); track invoice.id) {
                        <option [ngValue]="invoice.id">
                          {{ invoice.documentNumber }} - {{ invoice.outstandingAmount | finMoney }} due
                        </option>
                      }
                    </select>
                  </div>
                  <div class="fin-field">
                    <label for="applyAmount">Amount</label>
                    <input
                      id="applyAmount"
                      class="fin-input fin-input--numeric"
                      type="number"
                      step="0.01"
                      min="0.01"
                      [max]="receipt.unallocatedAmount"
                      [(ngModel)]="applyAmount"
                    />
                  </div>
                  <button
                    type="button"
                    class="fin-btn fin-btn--primary"
                    [disabled]="busy()"
                    (click)="allocate(receipt)"
                  >
                    Apply
                  </button>
                </div>
              }
            </fin-panel>
          }
        </div>
      </div>
    }
  `,
  styles: [
    `
      .fin-actions {
        display: flex;
        flex-wrap: wrap;
        gap: 0.375rem;
        align-items: center;
      }

      .fin-notice {
        margin: 0 0 1rem;
        padding: 0.625rem 0.875rem;
        border: 1px solid var(--border);
        border-left: 3px solid var(--pending);
        border-radius: var(--radius-sm);
        background: var(--card);
        font-size: 0.8125rem;
      }

      .fin-detail {
        display: grid;
        gap: 1.5rem;
      }

      @media (min-width: 1280px) {
        .fin-detail {
          grid-template-columns: 2fr 1fr;
          align-items: start;
        }
      }

      .fin-detail__side {
        display: flex;
        flex-direction: column;
        gap: 1.5rem;
      }

      .fin-dl {
        display: grid;
        gap: 0.5rem 1rem;
        margin: 0;
        font-size: 0.8125rem;
        grid-template-columns: auto 1fr;
      }

      .fin-dl dt {
        color: var(--muted-foreground);
      }

      .fin-dl dd {
        margin: 0;
      }

      .fin-apply {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
      }
    `,
  ],
})
export class ReceiptDetailComponent implements OnInit {
  private readonly receiptService = inject(ReceiptService);
  private readonly customerService = inject(CustomerService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  readonly id = input.required<string>();

  protected readonly document = signal<ReceiptDetail | null>(null);
  protected readonly openInvoices = signal<OpenDocument[]>([]);
  protected readonly loading = signal(true);
  protected readonly busy = signal(false);
  protected readonly failure = signal<string | null>(null);

  protected selectedInvoiceId = 0;
  protected applyAmount = 0;

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    const receiptId = Number(this.id());
    if (Number.isNaN(receiptId)) {
      this.failure.set('That receipt reference is not valid.');
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.failure.set(null);

    this.receiptService.get(receiptId).subscribe({
      next: (receipt) => {
        this.document.set(receipt);
        this.loading.set(false);
        this.loadOpenInvoices(receipt);
      },
      error: (error: ProblemDetails) => {
        this.failure.set(error.title);
        this.loading.set(false);
      },
    });
  }

  protected statusLabel(status: PostingStatus): string {
    return postingStatusLabels[status];
  }

  protected canAllocate(receipt: ReceiptDetail): boolean {
    return receipt.status === PostingStatus.Posted && this.auth.canEnterTransactions();
  }

  /** A receipt with cash still applied to invoices cannot be voided. */
  protected canVoid(receipt: ReceiptDetail): boolean {
    return (
      receipt.status === PostingStatus.Posted && receipt.allocatedAmount === 0 && this.auth.canApprove()
    );
  }

  protected invoiceRoute(id: number): string {
    return AppRoutes.invoiceDetail(id);
  }

  protected journalRoute(id: number): string {
    return AppRoutes.journalDetail(id);
  }

  protected allocate(receipt: ReceiptDetail): void {
    if (this.selectedInvoiceId === 0 || (Number(this.applyAmount) || 0) <= 0) {
      this.notifications.warn('Choose an invoice and enter an amount to apply.');
      return;
    }

    this.busy.set(true);

    this.receiptService
      .allocate(receipt.id, {
        customerInvoiceId: this.selectedInvoiceId,
        amount: Number(this.applyAmount),
      })
      .subscribe({
        next: (updated) => {
          this.busy.set(false);
          this.selectedInvoiceId = 0;
          this.applyAmount = 0;
          this.document.set(updated);
          this.notifications.success('Cash applied.');
          this.loadOpenInvoices(updated);
        },
        error: () => {
          this.busy.set(false);
          this.load();
        },
      });
  }

  protected async release(receipt: ReceiptDetail, allocationId: number, invoiceNumber: string): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Release the allocation to ${invoiceNumber}?`,
      'The amount returns to this receipt as unapplied cash, and the invoice shows it as outstanding again.',
    );

    if (!confirmed) {
      return;
    }

    this.receiptService.removeAllocation(receipt.id, allocationId).subscribe({
      next: (updated) => {
        this.document.set(updated);
        this.notifications.success('Allocation released.');
        this.loadOpenInvoices(updated);
      },
      error: () => this.load(),
    });
  }

  protected async voidReceipt(receipt: ReceiptDetail): Promise<void> {
    const result = await this.confirmService.ask({
      title: `Void ${receipt.receiptNumber}?`,
      message: 'A reversing journal is posted, so the cash is taken back out of the bank account.',
      warning: 'This cannot be undone.',
      severity: 'danger',
      confirmLabel: 'Void receipt',
      requireReason: true,
      reasonLabel: 'Reason for voiding',
      requireDate: true,
      dateLabel: 'Reversal date',
      defaultDate: receipt.receiptDate.slice(0, 10),
    });

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.receiptService
      .void(receipt.id, {
        reason: result.reason,
        reversalDate: result.date ?? null,
        rowVersion: receipt.rowVersion,
      })
      .subscribe({
        next: (voided) => {
          this.document.set(voided);
          this.notifications.success(`${voided.receiptNumber} voided.`);
        },
        error: () => this.load(),
      });
  }

  private loadOpenInvoices(receipt: ReceiptDetail): void {
    const allocated = new Set(receipt.allocations.map((allocation) => allocation.customerInvoiceId));

    this.customerService.openInvoices(receipt.customerId).subscribe({
      next: (documents) => this.openInvoices.set(documents.filter((document) => !allocated.has(document.id))),
      error: () => this.openInvoices.set([]),
    });
  }
}
