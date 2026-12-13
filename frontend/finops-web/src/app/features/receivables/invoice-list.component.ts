import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { DocumentStatus, documentStatusLabels, documentStatusOptions } from '@core/models/enums';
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

import { InvoiceListItem } from '../shared-finance/finance.models';
import { InvoiceService } from '../shared-finance/document.service';

@Component({
  selector: 'fin-invoice-list',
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
    <fin-page-header heading="Invoices" [trail]="['Invoices']">
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> New invoice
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
            placeholder="Number, description or reference"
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
        <label class="fin-check">
          <input type="checkbox" [(ngModel)]="overdueOnly" (change)="applyFilters()" />
          Overdue only
        </label>
        <button type="button" class="fin-btn" (click)="applyFilters()">Apply</button>
        <button type="button" class="fin-btn fin-btn--ghost" (click)="resetFilters()">Reset</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading invoices..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No invoices match these filters"
          message="Raise an invoice, or widen the date range."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Number</th>
                <th scope="col">Customer</th>
                <th scope="col">Date</th>
                <th scope="col">Due</th>
                <th scope="col" class="fin-numeric">Total</th>
                <th scope="col" class="fin-numeric">Outstanding</th>
                <th scope="col">Status</th>
              </tr>
            </thead>
            <tbody>
              @for (invoice of page().items; track invoice.id) {
                <tr>
                  <td class="fin-mono">
                    <a [routerLink]="detailRoute(invoice.id)">{{ invoice.documentNumber }}</a>
                  </td>
                  <td>{{ invoice.customerName }}</td>
                  <td>{{ invoice.documentDate | finDate }}</td>
                  <td>
                    {{ invoice.dueDate | finDate }}
                    @if (invoice.isOverdue) {
                      <span class="fin-overdue">overdue</span>
                    }
                  </td>
                  <td class="fin-numeric">{{ invoice.totalAmount | finMoney }}</td>
                  <td class="fin-numeric">{{ invoice.outstandingAmount | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="statusLabel(invoice.status)"
                      [toneOverride]="statusTone(invoice.status)"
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

      .fin-overdue {
        margin-left: 0.375rem;
        padding: 0.0625rem 0.3125rem;
        border-radius: var(--radius-pill);
        background: rgb(220 38 38 / 10%);
        color: var(--error);
        font-size: 0.625rem;
        text-transform: uppercase;
      }
    `,
  ],
})
export class InvoiceListComponent {
  private readonly invoiceService = inject(InvoiceService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<InvoiceListItem>>(emptyPage<InvoiceListItem>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly statusOptions = documentStatusOptions;
  protected readonly newRoute = AppRoutes.invoiceNew;
  protected readonly canEdit = this.auth.canEnterTransactions;

  protected search = '';
  protected status: DocumentStatus | null = null;
  protected fromDate = '';
  protected toDate = '';
  protected overdueOnly = false;

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.invoiceService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        search: this.search,
        status: this.status,
        fromDate: this.fromDate,
        toDate: this.toDate,
        overdueOnly: this.overdueOnly ? true : null,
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

  protected resetFilters(): void {
    this.search = '';
    this.status = null;
    this.fromDate = '';
    this.toDate = '';
    this.overdueOnly = false;
    this.applyFilters();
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
    return AppRoutes.invoiceDetail(id);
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
}
