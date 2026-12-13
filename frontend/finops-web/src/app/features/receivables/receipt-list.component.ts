import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { PostingStatus, postingStatusLabels } from '@core/models/enums';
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

import { ReceiptListItem } from '../shared-finance/finance.models';
import { ReceiptService } from '../shared-finance/settlement.service';

@Component({
  selector: 'fin-receipt-list',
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
      heading="Receipts"
      [trail]="['Receipts']"
      subheading="Cash is posted when it is recorded. Matching it to invoices can happen later."
    >
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> Record receipt
        </a>
      }
    </fin-page-header>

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
          <label for="from">From</label>
          <input id="from" class="fin-input" type="date" [(ngModel)]="fromDate" />
        </div>
        <div class="fin-field">
          <label for="to">To</label>
          <input id="to" class="fin-input" type="date" [(ngModel)]="toDate" />
        </div>
        <label class="fin-check">
          <input type="checkbox" [(ngModel)]="unallocatedOnly" (change)="applyFilters()" />
          Unapplied cash only
        </label>
        <button type="button" class="fin-btn" (click)="applyFilters()">Apply</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading receipts..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No receipts match these filters"
          message="Record a customer receipt to see it here."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Number</th>
                <th scope="col">Customer</th>
                <th scope="col">Date</th>
                <th scope="col">Bank account</th>
                <th scope="col" class="fin-numeric">Amount</th>
                <th scope="col" class="fin-numeric">Unapplied</th>
                <th scope="col">Status</th>
              </tr>
            </thead>
            <tbody>
              @for (receipt of page().items; track receipt.id) {
                <tr>
                  <td class="fin-mono">
                    <a [routerLink]="detailRoute(receipt.id)">{{ receipt.receiptNumber }}</a>
                  </td>
                  <td>{{ receipt.customerName }}</td>
                  <td>{{ receipt.receiptDate | finDate }}</td>
                  <td class="fin-muted">{{ receipt.bankAccountName }}</td>
                  <td class="fin-numeric">{{ receipt.amount | finMoney }}</td>
                  <td class="fin-numeric">{{ receipt.unallocatedAmount | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="statusLabel(receipt.status)"
                      [toneOverride]="receipt.status === 0 ? 'success' : 'error'"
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
      .fin-filters--padded {
        padding: 1rem 1.25rem;
        border-bottom: 1px solid var(--border);
        margin-bottom: 0;
      }

      .fin-check {
        display: inline-flex;
        gap: 0.375rem;
        align-items: center;
        font-size: 0.8125rem;
      }
    `,
  ],
})
export class ReceiptListComponent {
  private readonly receiptService = inject(ReceiptService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<ReceiptListItem>>(emptyPage<ReceiptListItem>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly newRoute = AppRoutes.receiptNew;
  protected readonly canEdit = this.auth.canEnterTransactions;

  protected search = '';
  protected fromDate = '';
  protected toDate = '';
  protected unallocatedOnly = false;

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.receiptService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        search: this.search,
        fromDate: this.fromDate,
        toDate: this.toDate,
        unallocatedOnly: this.unallocatedOnly ? true : null,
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
    return AppRoutes.receiptDetail(id);
  }

  protected statusLabel(status: PostingStatus): string {
    return postingStatusLabels[status];
  }
}
