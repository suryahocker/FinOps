import { ChangeDetectionStrategy, Component, OnInit, inject, input, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { PaymentStatus, paymentStatusLabels } from '@core/models/enums';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
import { IconComponent } from '@shared/components/icon.component';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PanelComponent } from '@shared/components/panel.component';
import { StatusBadgeComponent } from '@shared/components/status-badge.component';
import { ErrorStateComponent, LoadingStateComponent } from '@shared/components/state-views.component';
import { AccountingDatePipe } from '@shared/pipes/accounting-date.pipe';
import { MoneyPipe } from '@shared/pipes/money.pipe';
import { TimestampPipe } from '@shared/pipes/timestamp.pipe';

import { PaymentDetail } from '../shared-finance/finance.models';
import { PaymentService } from '../shared-finance/settlement.service';

/**
 * Payment detail and its five lifecycle commands. The approve button is hidden for the user who
 * prepared or submitted it, because the server refuses that for the same reason (BR-003).
 */
@Component({
  selector: 'fin-payment-detail',
  standalone: true,
  imports: [
    RouterLink,
    PageHeaderComponent,
    PanelComponent,
    StatusBadgeComponent,
    LoadingStateComponent,
    ErrorStateComponent,
    IconComponent,
    MoneyPipe,
    AccountingDatePipe,
    TimestampPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @let payment = document();

    @if (loading()) {
      <fin-loading-state />
    } @else if (failure()) {
      <fin-error-state [message]="failure()!" (retry)="load()" />
    } @else if (payment) {
      <fin-page-header
        [heading]="payment.paymentNumber"
        [trail]="['Payments', payment.paymentNumber]"
        [subheading]="payment.vendorCode + ' - ' + payment.vendorName"
      >
        <div headerActions class="fin-actions">
          <fin-status-badge
            [text]="statusLabel(payment.status)"
            [toneOverride]="statusTone(payment.status)"
          />

          @if (canEditDraft(payment)) {
            <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(payment.id)">Edit</a>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--navy" (click)="submit(payment)">
              Submit for approval
            </button>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="deleteDraft(payment)">
              Delete draft
            </button>
          }

          @if (canApprovePayment(payment)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--success" (click)="approve(payment)">
              <fin-icon name="check" [size]="14" /> Approve
            </button>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="reject(payment)">
              <fin-icon name="cross" [size]="14" /> Reject
            </button>
          }

          @if (canPost(payment)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--navy" (click)="post(payment)">
              Release and post
            </button>
          }

          @if (canVoid(payment)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="voidPayment(payment)">
              Void
            </button>
          }
        </div>
      </fin-page-header>

      @if (payment.status === statuses.Submitted && !canApprovePayment(payment)) {
        <p class="fin-notice">
          You prepared or submitted this payment, so another authorised user must approve it.
        </p>
      }

      @if (payment.rejectionReason) {
        <p class="fin-notice fin-notice--warn">Returned to draft: {{ payment.rejectionReason }}</p>
      }

      @if (payment.voidReason) {
        <p class="fin-notice fin-notice--warn">Voided: {{ payment.voidReason }}</p>
      }

      <div class="fin-detail">
        <fin-panel title="Bills settled" [flush]="true">
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <thead>
                <tr>
                  <th scope="col">Bill</th>
                  <th scope="col">Date</th>
                  <th scope="col">Due</th>
                  <th scope="col" class="fin-numeric">Bill total</th>
                  <th scope="col" class="fin-numeric">Paid</th>
                </tr>
              </thead>
              <tbody>
                @for (allocation of payment.allocations; track allocation.id) {
                  <tr>
                    <td class="fin-mono">
                      <a [routerLink]="billRoute(allocation.vendorBillId)">{{ allocation.billNumber }}</a>
                    </td>
                    <td>{{ allocation.billDate | finDate }}</td>
                    <td>{{ allocation.dueDate | finDate }}</td>
                    <td class="fin-numeric">{{ allocation.billTotal | finMoney }}</td>
                    <td class="fin-numeric">{{ allocation.allocatedAmount | finMoney }}</td>
                  </tr>
                }
              </tbody>
              <tfoot>
                <tr>
                  <td colspan="4">Payment total</td>
                  <td class="fin-numeric">{{ payment.amount | finMoney }}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        </fin-panel>

        <div class="fin-detail__side">
          <fin-panel title="Details">
            <dl class="fin-dl">
              <dt>Payment date</dt>
              <dd>{{ payment.paymentDate | finDate }}</dd>
              <dt>Period</dt>
              <dd>
                {{ payment.periodLabel }}
                <span class="fin-muted">({{ payment.periodIsOpen ? 'open' : 'closed' }})</span>
              </dd>
              <dt>Pay from</dt>
              <dd>{{ payment.bankAccountName }}</dd>
              <dt>Reference</dt>
              <dd>{{ payment.reference ?? '-' }}</dd>
              <dt>Journal</dt>
              <dd>
                @if (payment.journalId) {
                  <a [routerLink]="journalRoute(payment.journalId)">{{ payment.journalNumber }}</a>
                } @else {
                  <span class="fin-muted">Not posted yet</span>
                }
              </dd>
            </dl>
          </fin-panel>

          <fin-panel title="Approval trail">
            <dl class="fin-dl">
              <dt>Prepared</dt>
              <dd>
                {{ payment.createdByName ?? '-' }}<br />
                <span class="fin-muted">{{ payment.createdAtUtc | finTimestamp }}</span>
              </dd>
              @if (payment.submittedByName) {
                <dt>Submitted</dt>
                <dd>
                  {{ payment.submittedByName }}<br />
                  <span class="fin-muted">{{ payment.submittedAtUtc | finTimestamp }}</span>
                </dd>
              }
              @if (payment.approvedByName) {
                <dt>Approved</dt>
                <dd>
                  {{ payment.approvedByName }}<br />
                  <span class="fin-muted">{{ payment.approvedAtUtc | finTimestamp }}</span>
                </dd>
              }
              @if (payment.postedByName) {
                <dt>Released</dt>
                <dd>
                  {{ payment.postedByName }}<br />
                  <span class="fin-muted">{{ payment.postedAtUtc | finTimestamp }}</span>
                </dd>
              }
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
export class PaymentDetailComponent implements OnInit {
  private readonly paymentService = inject(PaymentService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly document = signal<PaymentDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);
  protected readonly statuses = PaymentStatus;

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    const paymentId = Number(this.id());
    if (Number.isNaN(paymentId)) {
      this.failure.set('That payment reference is not valid.');
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.failure.set(null);

    this.paymentService.get(paymentId).subscribe({
      next: (payment) => {
        this.document.set(payment);
        this.loading.set(false);
      },
      error: (error: ProblemDetails) => {
        this.failure.set(error.title);
        this.loading.set(false);
      },
    });
  }

  protected statusLabel(status: PaymentStatus): string {
    return paymentStatusLabels[status];
  }

  protected statusTone(status: PaymentStatus): 'success' | 'pending' | 'error' | 'info' | 'neutral' {
    switch (status) {
      case PaymentStatus.Posted:
        return 'success';
      case PaymentStatus.Approved:
        return 'info';
      case PaymentStatus.Submitted:
        return 'pending';
      case PaymentStatus.Voided:
        return 'error';
      default:
        return 'neutral';
    }
  }

  protected canEditDraft(payment: PaymentDetail): boolean {
    return payment.status === PaymentStatus.Draft && this.auth.canEnterTransactions();
  }

  protected canApprovePayment(payment: PaymentDetail): boolean {
    if (payment.status !== PaymentStatus.Submitted || !this.auth.canApprove()) {
      return false;
    }

    const me = this.auth.currentUser()?.fullName ?? '';

    return payment.submittedByName !== me && payment.createdByName !== me;
  }

  protected canPost(payment: PaymentDetail): boolean {
    return payment.status === PaymentStatus.Approved && this.auth.canApprove();
  }

  protected canVoid(payment: PaymentDetail): boolean {
    return payment.status === PaymentStatus.Posted && this.auth.canApprove();
  }

  protected editRoute(id: number): string {
    return AppRoutes.paymentEdit(id);
  }

  protected billRoute(id: number): string {
    return AppRoutes.billDetail(id);
  }

  protected journalRoute(id: number): string {
    return AppRoutes.journalDetail(id);
  }

  protected async submit(payment: PaymentDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Submit ${payment.paymentNumber} for approval?`,
      `${payment.amount.toFixed(2)} will be sent for review. The payment locks until it is approved or returned.`,
    );

    if (confirmed) {
      this.run(this.paymentService.submit(payment.id, payment.rowVersion), 'submitted for approval');
    }
  }

  protected async approve(payment: PaymentDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Approve ${payment.paymentNumber}?`,
      `This approves ${payment.amount.toFixed(2)} for release to ${payment.vendorName}.`,
    );

    if (confirmed) {
      this.run(this.paymentService.approve(payment.id, payment.rowVersion), 'approved');
    }
  }

  protected async reject(payment: PaymentDetail): Promise<void> {
    const result = await this.confirmService.askWithReason(
      `Reject ${payment.paymentNumber}?`,
      'The payment returns to draft so the preparer can correct it.',
    );

    if (result.confirmed && result.reason) {
      this.run(
        this.paymentService.reject(payment.id, { reason: result.reason, rowVersion: payment.rowVersion }),
        'returned to draft',
      );
    }
  }

  protected async post(payment: PaymentDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Release ${payment.paymentNumber}?`,
      `${payment.amount.toFixed(2)} will be posted: debit Accounts Payable, credit ${payment.bankAccountName}.`,
      'Releasing cannot be undone. Correcting it means voiding the payment, which reverses the journal.',
    );

    if (confirmed) {
      this.run(this.paymentService.post(payment.id, payment.rowVersion), 'released and posted');
    }
  }

  protected async voidPayment(payment: PaymentDetail): Promise<void> {
    const result = await this.confirmService.ask({
      title: `Void ${payment.paymentNumber}?`,
      message:
        'A reversing journal is posted and the bills it settled become outstanding again.',
      warning: 'This cannot be undone.',
      severity: 'danger',
      confirmLabel: 'Void payment',
      requireReason: true,
      reasonLabel: 'Reason for voiding',
      requireDate: true,
      dateLabel: 'Reversal date',
      defaultDate: payment.paymentDate.slice(0, 10),
    });

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.paymentService
      .void(payment.id, {
        reason: result.reason,
        reversalDate: result.date ?? null,
        rowVersion: payment.rowVersion,
      })
      .subscribe({
        next: (voided) => {
          this.document.set(voided);
          this.notifications.success(`${voided.paymentNumber} voided.`);
        },
        error: () => this.load(),
      });
  }

  protected async deleteDraft(payment: PaymentDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Delete draft ${payment.paymentNumber}?`,
      'The draft is removed. Its number is not reused.',
    );

    if (!confirmed) {
      return;
    }

    this.paymentService.deleteDraft(payment.id, payment.rowVersion).subscribe({
      next: () => {
        this.notifications.success(`${payment.paymentNumber} deleted.`);
        void this.router.navigateByUrl(AppRoutes.payments);
      },
      error: () => this.load(),
    });
  }

  private run(command: ReturnType<PaymentService['submit']>, pastTense: string): void {
    command.subscribe({
      next: (payment) => {
        this.document.set(payment);
        this.notifications.success(`${payment.paymentNumber} ${pastTense}.`);
      },
      error: () => this.load(),
    });
  }
}
