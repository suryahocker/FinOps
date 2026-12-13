import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { PagedResult, emptyPage } from '@core/models/paged-result';
import { ProblemDetails } from '@core/models/problem-details';
import { ConfirmService } from '@core/services/confirm.service';
import { NotificationService } from '@core/services/notification.service';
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
import { MoneyPipe } from '@shared/pipes/money.pipe';

import { CustomerListItem } from '../shared-finance/finance.models';
import { CustomerService } from '../shared-finance/party.service';

@Component({
  selector: 'fin-customer-list',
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
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="Customers"
      [trail]="['Customers']"
      subheading="Outstanding is the total still unsettled on issued invoices."
    >
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> New customer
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
            placeholder="Code or name"
            [(ngModel)]="search"
            (keyup.enter)="applyFilters()"
          />
        </div>
        <div class="fin-field">
          <label for="status">Status</label>
          <select id="status" class="fin-select" [(ngModel)]="activeFilter" (change)="applyFilters()">
            <option [ngValue]="null">All</option>
            <option [ngValue]="true">Active</option>
            <option [ngValue]="false">Inactive</option>
          </select>
        </div>
        <button type="button" class="fin-btn" (click)="applyFilters()">Apply</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading customers..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No customers match these filters"
          message="Create a customer to start raising invoices."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Code</th>
                <th scope="col">Name</th>
                <th scope="col">Email</th>
                <th scope="col" class="fin-numeric">Terms</th>
                <th scope="col" class="fin-numeric">Outstanding</th>
                <th scope="col">Status</th>
                <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (customer of page().items; track customer.id) {
                <tr>
                  <td class="fin-mono">{{ customer.customerCode }}</td>
                  <td>{{ customer.name }}</td>
                  <td class="fin-muted">{{ customer.email ?? '-' }}</td>
                  <td class="fin-numeric">{{ customer.paymentTermDays }} days</td>
                  <td class="fin-numeric">{{ customer.outstandingAmount | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="customer.isActive ? 'Active' : 'Inactive'"
                      [toneOverride]="customer.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td>
                    <div class="fin-table__actions">
                      @if (canEdit()) {
                        <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(customer.id)">Edit</a>
                      }
                      @if (canApprove()) {
                        <button
                          type="button"
                          class="fin-btn fin-btn--sm"
                          [class.fin-btn--danger]="customer.isActive"
                          (click)="toggleActive(customer)"
                        >
                          {{ customer.isActive ? 'Deactivate' : 'Activate' }}
                        </button>
                      }
                    </div>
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
    `,
  ],
})
export class CustomerListComponent {
  private readonly customerService = inject(CustomerService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<CustomerListItem>>(emptyPage<CustomerListItem>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly newRoute = AppRoutes.customerNew;
  protected readonly canEdit = this.auth.canEnterTransactions;
  protected readonly canApprove = this.auth.canApprove;

  protected search = '';
  protected activeFilter: boolean | null = null;

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.customerService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        search: this.search,
        isActive: this.activeFilter,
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

  protected editRoute(id: number): string {
    return AppRoutes.customerEdit(id);
  }

  protected async toggleActive(customer: CustomerListItem): Promise<void> {
    if (customer.isActive) {
      const confirmed = await this.confirmService.askDestructive(
        `Deactivate ${customer.customerCode}?`,
        `${customer.name} can no longer be selected on new invoices or receipts.`,
        'A customer with open invoices cannot be deactivated.',
      );

      if (!confirmed) {
        return;
      }
    }

    this.customerService.setActive(customer.id, !customer.isActive).subscribe({
      next: () => {
        this.notifications.success(
          `${customer.customerCode} ${customer.isActive ? 'deactivated' : 'activated'}.`,
        );
        this.load();
      },
      error: () => undefined,
    });
  }
}
