import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { DocumentStatus, documentStatusLabels } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import { ErrorStateComponent, LoadingStateComponent } from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { TimestampPipe } from '@shared/pipes/timestamp.pipe';

import { BillDetail } from '../shared-finance/finance.models';
import { BillService } from '../shared-finance/document.service';

@Component({
  selector: 'fin-bill-detail',
  standalone: true,
  imports: [
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    StatusBadgeComponent,
    LoadingStateComponent,
    ErrorStateComponent,
    MoneyPipe,
    AccountingDatePipe,
    TimestampPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let bill = document();

    @if (loading()) {
      <fin-loading-state />
    } @else if (failure()) {
      <fin-error-state [message]="failure()!" (retry)="load()" />
    } @else if (bill) {
      <fin-page-header
        [heading]="bill.documentNumber"
        [trail]="['Bills', bill.documentNumber]"
        [subheading]="bill.description"
      >
        <div headerActions class="fin-actions">
          <fin-status-badge [text]="statusLabel(bill.status)" [toneOverride]="statusTone(bill.status)" />

          @if (canEditDraft(bill)) {
            <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(bill.id)">Edit</a>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--navy" (click)="receive(bill)">
              Receive and post
            </button>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="deleteDraft(bill)">
              Delete draft
            </button>
          }

          @if (canVoid(bill)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="voidBill(bill)">
              Void
            </button>
          }
        </div>
      </fin-page-header>

      @if (bill.voidReason) {
        <p class="fin-notice fin-notice--warn">Voided: {{ bill.voidReason }}</p>
      }

      <div class="fin-detail">
        <fin-panel title="Lines" [flush]="true">
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <thead>
                <tr>
                  <th scope="col">#</th>
                  <th scope="col">Expense account</th>
                  <th scope="col">Description</th>
                  <th scope="col" class="fin-numeric">Quantity</th>
                  <th scope="col" class="fin-numeric">Unit price</th>
                  <th scope="col" class="fin-numeric">Amount</th>
                </tr>
              </thead>
              <tbody>
                @for (line of bill.lines; track line.id) {
                  <tr>
                    <td class="fin-muted">{{ line.lineNumber }}</td>
                    <td><span class="fin-mono">{{ line.accountCode }}</span> {{ line.accountName }}</td>
                    <td>{{ line.description }}</td>
                    <td class="fin-numeric">{{ line.quantity }}</td>
                    <td class="fin-numeric">{{ line.unitPrice | finMoney }}</td>
                    <td class="fin-numeric">{{ line.amount | finMoney }}</td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <td colspan="5">Total</td>
                  <td class="fin-numeric">{{ bill.totalAmount | finMoney }}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        </fin-panel>

        <div class="fin-detail__side">
          <fin-panel title="Settlement">
            <dl class="fin-dl">
              <dt>Total</dt>
              <dd>{{ bill.totalAmount | finMoney }}</dd>
              <dt>Settled</dt>
              <dd>{{ bill.allocatedAmount | finMoney }}</dd>
              <dt>Outstanding</dt>
              <dd><strong>{{ bill.outstandingAmount | finMoney }}</strong></dd>
            </dl>
          </fin-panel>

          <fin-panel title="Details">
            <dl class="fin-dl">
              <dt>Vendor</dt>
              <dd>{{ bill.vendorCode }} - {{ bill.vendorName }}</dd>
              <dt>Bill date</dt>
              <dd>{{ bill.documentDate | finDate }}</dd>
              <dt>Due date</dt>
              <dd>{{ bill.dueDate | finDate }}</dd>
              <dt>Reference</dt>
              <dd>{{ bill.reference ?? '-' }}</dd>
              <dt>Journal</dt>
              <dd>
                @if (bill.journalId) {
                  <a [routerLink]="journalRoute(bill.journalId)">{{ bill.journalNumber }}</a>
                } @else {
                  <span class="fin-muted">Not posted yet</span>
                }
              </dd>
              <dt>Created</dt>
              <dd>
                {{ bill.createdByName ?? '-' }}<br />
                <span class="fin-muted">{{ bill.createdAtUtc | finTimestamp }}</span>
              </dd>
            </dl>
          </fin-panel>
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
        border-left: 3px solid var(--info);
        border-radius: var(--radius-sm);
        background: var(--card);
        font-size: 0.8125rem;
      }

      .fin-notice--warn {
        border-left-color: var(--pending);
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
    `,
  ],
})
export class BillDetailComponent implements OnInit {
  private readonly billService = inject(BillService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly document = signal<BillDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    const billId = Number(this.id());
    if (Number.isNaN(billId)) {
      this.failure.set('That bill reference is not valid.');
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.failure.set(null);

    this.billService.get(billId).subscribe({
      next: (bill) => {
        this.document.set(bill);
        this.loading.set(false);
      },
      error: (error: ProblemDetails) => {
        this.failure.set(error.title);
        this.loading.set(false);
      },
    });
  }

  protected statusLabel(status: DocumentStatus): string {
    return documentStatusLabels[status];
  }

  protected statusTone(status: DocumentStatus): 'success' | 'pending' | 'error' | 'info' | 'neutral' {
    switch (status) {
      case DocumentStatus.Paid:
        return 'success';
      case DocumentStatus.PartiallyPaid:
        return 'info';
      case DocumentStatus.Issued:
        return 'pending';
      case DocumentStatus.Voided:
        return 'error';
      default:
        return 'neutral';
    }
  }

  protected canEditDraft(bill: BillDetail): boolean {
    return bill.status === DocumentStatus.Draft && this.auth.canEnterTransactions();
  }

  /** Only a posted bill with nothing settled against it can be voided. */
  protected canVoid(bill: BillDetail): boolean {
    return (
      bill.status !== DocumentStatus.Draft &&
      bill.status !== DocumentStatus.Voided &&
      bill.allocatedAmount === 0 &&
      this.auth.canApprove()
    );
  }

  protected editRoute(id: number): string {
    return AppRoutes.billEdit(id);
  }

  protected journalRoute(id: number): string {
    return AppRoutes.journalDetail(id);
  }

  protected async receive(bill: BillDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Receive ${bill.documentNumber}?`,
      `This posts ${bill.totalAmount.toFixed(2)} to the ledger: debit the expense accounts, credit Accounts Payable.`,
      'Once received the bill cannot be edited. Correcting it means voiding it, which reverses the journal.',
    );

    if (!confirmed) {
      return;
    }

    this.billService.receive(bill.id, bill.rowVersion).subscribe({
      next: (issued) => {
        this.document.set(issued);
        this.notifications.success(`${issued.documentNumber} received and posted.`);
      },
      error: () => this.load(),
    });
  }

  protected async deleteDraft(bill: BillDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Delete draft ${bill.documentNumber}?`,
      'The draft is removed. Its number is not reused.',
    );

    if (!confirmed) {
      return;
    }

    this.billService.deleteDraft(bill.id, bill.rowVersion).subscribe({
      next: () => {
        this.notifications.success(`${bill.documentNumber} deleted.`);
        void this.router.navigateByUrl(AppRoutes.bills);
      },
      error: () => this.load(),
    });
  }

  protected async voidBill(bill: BillDetail): Promise<void> {
    const result = await this.confirmService.ask({
      title: `Void ${bill.documentNumber}?`,
      message: 'A reversing journal is posted. The bill stays in the ledger alongside its reversal.',
      warning: 'This cannot be undone.',
      severity: 'danger',
      confirmLabel: 'Void bill',
      requireReason: true,
      reasonLabel: 'Reason for voiding',
      requireDate: true,
      dateLabel: 'Reversal date',
      defaultDate: bill.documentDate.slice(0, 10),
    });

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.billService
      .void(bill.id, {
        reason: result.reason,
        reversalDate: result.date ?? null,
        rowVersion: bill.rowVersion,
      })
      .subscribe({
        next: (voided) => {
          this.document.set(voided);
          this.notifications.success(`${voided.documentNumber} voided.`);
        },
        error: () => this.load(),
      });
  }
}
