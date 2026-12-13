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

import { VendorListItem } from '../shared-finance/finance.models';
import { VendorService } from '../shared-finance/party.service';

@Component({
  selector: 'fin-vendor-list',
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
      heading="Vendors"
      [trail]="['Vendors']"
      subheading="Outstanding is the total still unsettled on received bills."
    >
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> New vendor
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
        <fin-loading-state message="Loading vendors..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No vendors match these filters"
          message="Create a vendor to start recording bills."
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
              @for (vendor of page().items; track vendor.id) {
                <tr>
                  <td class="fin-mono">{{ vendor.vendorCode }}</td>
                  <td>{{ vendor.name }}</td>
                  <td class="fin-muted">{{ vendor.email ?? '-' }}</td>
                  <td class="fin-numeric">{{ vendor.paymentTermDays }} days</td>
                  <td class="fin-numeric">{{ vendor.outstandingAmount | finMoney }}</td>
                  <td>
                    <fin-status-badge
                      [text]="vendor.isActive ? 'Active' : 'Inactive'"
                      [toneOverride]="vendor.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td>
                    <div class="fin-table__actions">
                      @if (canEdit()) {
                        <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(vendor.id)">Edit</a>
                      }
                      @if (canApprove()) {
                        <button
                          type="button"
                          class="fin-btn fin-btn--sm"
                          [class.fin-btn--danger]="vendor.isActive"
                          (click)="toggleActive(vendor)"
                        >
                          {{ vendor.isActive ? 'Deactivate' : 'Activate' }}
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
export class VendorListComponent {
  private readonly vendorService = inject(VendorService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<VendorListItem>>(emptyPage<VendorListItem>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly newRoute = AppRoutes.vendorNew;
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

    this.vendorService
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
    return AppRoutes.vendorEdit(id);
  }

  protected async toggleActive(vendor: VendorListItem): Promise<void> {
    if (vendor.isActive) {
      const confirmed = await this.confirmService.askDestructive(
        `Deactivate ${vendor.vendorCode}?`,
        `${vendor.name} can no longer be selected on new bills or payments.`,
        'A vendor with open bills cannot be deactivated.',
      );

      if (!confirmed) {
        return;
      }
    }

    this.vendorService.setActive(vendor.id, !vendor.isActive).subscribe({
      next: () => {
        this.notifications.success(
          `${vendor.vendorCode} ${vendor.isActive ? 'deactivated' : 'activated'}.`,
        );
        this.load();
      },
      error: () => undefined,
    });
  }
}
