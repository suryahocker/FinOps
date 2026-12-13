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

import { InvoiceDetail } from '../shared-finance/finance.models';
import { InvoiceService } from '../shared-finance/document.service';

@Component({
  selector: 'fin-invoice-detail',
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
    @let invoice = document();

    @if (loading()) {
      <fin-loading-state />
    } @else if (failure()) {
      <fin-error-state [message]="failure()!" (retry)="load()" />
    } @else if (invoice) {
      <fin-page-header
        [heading]="invoice.documentNumber"
        [trail]="['Invoices', invoice.documentNumber]"
        [subheading]="invoice.description"
      >
        <div headerActions class="fin-actions">
          <fin-status-badge [text]="statusLabel(invoice.status)" [toneOverride]="statusTone(invoice.status)" />

          @if (canEditDraft(invoice)) {
            <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(invoice.id)">Edit</a>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--navy" (click)="issue(invoice)">
              Issue and post
            </button>
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="deleteDraft(invoice)">
              Delete draft
            </button>
          }

          @if (canVoid(invoice)) {
            <button type="button" class="fin-btn fin-btn--sm fin-btn--danger" (click)="voidInvoice(invoice)">
              Void
            </button>
          }
        </div>
      </fin-page-header>

      @if (invoice.voidReason) {
        <p class="fin-notice fin-notice--warn">Voided: {{ invoice.voidReason }}</p>
      }

      <div class="fin-detail">
        <fin-panel title="Lines" [flush]="true">
          <div class="fin-table-wrap">
            <table class="fin-table fin-table--total">
              <thead>
                <tr>
                  <th scope="col">#</th>
                  <th scope="col">Revenue account</th>
                  <th scope="col">Description</th>
                  <th scope="col" class="fin-numeric">Quantity</th>
                  <th scope="col" class="fin-numeric">Unit price</th>
                  <th scope="col" class="fin-numeric">Amount</th>
                </tr>
              </thead>
              <tbody>
                @for (line of invoice.lines; track line.id) {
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
                  <td class="fin-numeric">{{ invoice.totalAmount | finMoney }}</td>
                </tr>
              </tfoot>
            </table>
          </div>
        </fin-panel>

        <div class="fin-detail__side">
          <fin-panel title="Settlement">
            <dl class="fin-dl">
              <dt>Total</dt>
              <dd>{{ invoice.totalAmount | finMoney }}</dd>
              <dt>Settled</dt>
              <dd>{{ invoice.allocatedAmount | finMoney }}</dd>
              <dt>Outstanding</dt>
              <dd><strong>{{ invoice.outstandingAmount | finMoney }}</strong></dd>
            </dl>
          </fin-panel>

          <fin-panel title="Details">
            <dl class="fin-dl">
              <dt>Customer</dt>
              <dd>{{ invoice.customerCode }} - {{ invoice.customerName }}</dd>
              <dt>Invoice date</dt>
              <dd>{{ invoice.documentDate | finDate }}</dd>
              <dt>Due date</dt>
              <dd>{{ invoice.dueDate | finDate }}</dd>
              <dt>Reference</dt>
              <dd>{{ invoice.reference ?? '-' }}</dd>
              <dt>Journal</dt>
              <dd>
                @if (invoice.journalId) {
                  <a [routerLink]="journalRoute(invoice.journalId)">{{ invoice.journalNumber }}</a>
                } @else {
                  <span class="fin-muted">Not posted yet</span>
                }
              </dd>
              <dt>Created</dt>
              <dd>
                {{ invoice.createdByName ?? '-' }}<br />
                <span class="fin-muted">{{ invoice.createdAtUtc | finTimestamp }}</span>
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
export class InvoiceDetailComponent implements OnInit {
  private readonly invoiceService = inject(InvoiceService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly id = input.required<string>();

  protected readonly document = signal<InvoiceDetail | null>(null);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    const invoiceId = Number(this.id());
    if (Number.isNaN(invoiceId)) {
      this.failure.set('That invoice reference is not valid.');
      this.loading.set(false);
      return;
    }

    this.loading.set(true);
    this.failure.set(null);

    this.invoiceService.get(invoiceId).subscribe({
      next: (invoice) => {
        this.document.set(invoice);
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

  protected canEditDraft(invoice: InvoiceDetail): boolean {
    return invoice.status === DocumentStatus.Draft && this.auth.canEnterTransactions();
  }

  /** Only a posted invoice with nothing settled against it can be voided. */
  protected canVoid(invoice: InvoiceDetail): boolean {
    return (
      invoice.status !== DocumentStatus.Draft &&
      invoice.status !== DocumentStatus.Voided &&
      invoice.allocatedAmount === 0 &&
      this.auth.canApprove()
    );
  }

  protected editRoute(id: number): string {
    return AppRoutes.invoiceEdit(id);
  }

  protected journalRoute(id: number): string {
    return AppRoutes.journalDetail(id);
  }

  protected async issue(invoice: InvoiceDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Issue ${invoice.documentNumber}?`,
      `This posts ${invoice.totalAmount.toFixed(2)} to the ledger: debit Accounts Receivable, credit revenue.`,
      'Once issued the invoice cannot be edited. Correcting it means voiding it, which reverses the journal.',
    );

    if (!confirmed) {
      return;
    }

    this.invoiceService.issue(invoice.id, invoice.rowVersion).subscribe({
      next: (issued) => {
        this.document.set(issued);
        this.notifications.success(`${issued.documentNumber} issued and posted.`);
      },
      error: () => this.load(),
    });
  }

  protected async deleteDraft(invoice: InvoiceDetail): Promise<void> {
    const confirmed = await this.confirmService.askDestructive(
      `Delete draft ${invoice.documentNumber}?`,
      'The draft is removed. Its number is not reused.',
    );

    if (!confirmed) {
      return;
    }

    this.invoiceService.deleteDraft(invoice.id, invoice.rowVersion).subscribe({
      next: () => {
        this.notifications.success(`${invoice.documentNumber} deleted.`);
        void this.router.navigateByUrl(AppRoutes.invoices);
      },
      error: () => this.load(),
    });
  }

  protected async voidInvoice(invoice: InvoiceDetail): Promise<void> {
    const result = await this.confirmService.ask({
      title: `Void ${invoice.documentNumber}?`,
      message: 'A reversing journal is posted. The invoice stays in the ledger alongside its reversal.',
      warning: 'This cannot be undone.',
      severity: 'danger',
      confirmLabel: 'Void invoice',
      requireReason: true,
      reasonLabel: 'Reason for voiding',
      requireDate: true,
      dateLabel: 'Reversal date',
      defaultDate: invoice.documentDate.slice(0, 10),
    });

    if (!result.confirmed || !result.reason) {
      return;
    }

    this.invoiceService
      .void(invoice.id, {
        reason: result.reason,
        reversalDate: result.date ?? null,
        rowVersion: invoice.rowVersion,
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
