import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { PaymentStatus, paymentStatusLabels, paymentStatusOptions } from '@core/models/enums';
import { PagedResult, emptyPage } from '@core/models/paged-result';
import { ProblemDetails } from '@core/models/problem-details';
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

import { PaymentListItem, PendingPayment } from '../shared-finance/finance.models';
import { PaymentService } from '../shared-finance/settlement.service';

@Component({
  selector: 'fin-payment-list',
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
      heading="Payments"
      [trail]="['Payments']"
      subheading="A payment is prepared by one person and released by another."
    >
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> New payment
        </a>
      }
    </fin-page-header>

    @if (canApprove() && pending().length > 0) {
      <fin-panel
        title="Awaiting your approval"
        description="Payments submitted by other users"
        [flush]="true"
      >
        <span panelActions class="fin-count">{{ pending().length }} open</span>

        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Number</th>
                <th scope="col">Vendor</th>
                <th scope="col">Date</th>
                <th scope="col">Submitted by</th>
                <th scope="col" class="fin-numeric">Amount</th>
                <th scope="col"></th>
              </tr>
            </thead>
            <tbody>
              @for (item of pending(); track item.id) {
                <tr>
                  <td class="fin-mono">
                    <a [routerLink]="detailRoute(item.id)">{{ item.paymentNumber }}</a>
                  </td>
                  <td>{{ item.vendorName }}</td>
                  <td>{{ item.paymentDate | finDate }}</td>
                  <td class="fin-muted">{{ item.submittedByName ?? 'unknown' }}</td>
                  <td class="fin-numeric">{{ item.amount | finMoney }}</td>
                  <td>
                    <a class="fin-btn fin-btn--sm" [routerLink]="detailRoute(item.id)">Review</a>
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </fin-panel>
    }

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded">
        <div class="fin-field">
          <label for="search">Search</label>
          <input
            id="search"
            class="fin-input"
            type="search"
            placeholder="Number or reference"
            [(ngModel)]="search"
            (keyup.enter)="applyFilters()"
          />
        </div>
        <div class="fin-field">
          <label for="status">Status</label>
          <select id="status" class="fin-select" [(ngModel)]="status" (change)="applyFilters()">
            <option [ngValue]="null">All statuses</option>
            @for (option of statusOptions; track option.value) {
              <option [ngValue]="option.value">{{ option.label }}</option>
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
        <button type="button" class="fin-btn" (click)="applyFilters()">Apply</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading payments..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No payments match these filters"
          message="Prepare a payment against an outstanding bill."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Number</th>
                <th scope="col">Vendor</th>
                <th scope="col">Date</th>
                <th scope="col">Bank account</th>
                <th scope="col">Prepared by</th>
                <th scope="col" class="fin-numeric">Amount</th>
                <th scope="col">Status</th>
              </tr>
            </thead>
            <tbody>
              @for (payment of page().items; track payment.id) {
                <tr>
                  <td class="fin-mono">
                    <a [routerLink]="detailRoute(payment.id)">{{ payment.paymentNumber }}</a>
                  </td>
                  <td>{{ payment.vendorName }}</td>
                  <td>{{ payment.paymentDate | finDate }}</td>
                  <td class="fin-muted">{{ payment.bankAccountName }}</td>
                  <td class="fin-muted">{{ payment.createdByName ?? '-' }}</td>
                  <td class="fin-numeric">{{ payment.amount | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="statusLabel(payment.status)"
                      [toneOverride]="statusTone(payment.status)"
                    />
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>

        <fin-paginator
          [page]="page().page"
          [pageSize]="page().pageSize"
          [totalCount]="page().totalCount"
          [totalPages]="page().totalPages"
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

      .fin-filters--padded {
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
        margin-bottom: 0;
      }

      .fin-count {
        padding: 0.125rem 0.5rem;
        border-radius: var(--radius-pill);
        background: rgb(217 119 6 / 10%);
        color: var(--pending);
        font-size: 0.6875rem;
        font-weight: 600;
      }
    `,
  ],
})
export class PaymentListComponent {
  private readonly paymentService = inject(PaymentService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<PaymentListItem>>(emptyPage<PaymentListItem>());
  protected readonly pending = signal<PendingPayment[]>([]);
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly statusOptions = paymentStatusOptions;
  protected readonly newRoute = AppRoutes.paymentNew;
  protected readonly canEdit = this.auth.canEnterTransactions;
  protected readonly canApprove = this.auth.canApprove;

  protected search = '';
  protected status: PaymentStatus | null = null;
  protected fromDate = '';
  protected toDate = '';

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.load();

    if (this.auth.canApprove()) {
      this.loadPending();
    }
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.paymentService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        search: this.search,
        status: this.status,
        fromDate: this.fromDate,
        toDate: this.toDate,
      })
      .subscribe({
        next: (result) => {
          this.page.set(result);
          this.loading.set(false);
        },
        error: (error: ProblemDetails) => {
          this.failure.set(error.title);
          this.loading.set(false);
        },
      });
  }

  protected applyFilters(): void {
    this.currentPage = 1;
    this.load();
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

  protected detailRoute(id: number): string {
    return AppRoutes.paymentDetail(id);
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

  private loadPending(): void {
    this.paymentService.pendingApprovals().subscribe({
      next: (items) => this.pending.set(items),
      error: () => this.pending.set([]),
    });
  }
}
