import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { AccountType, accountTypeLabels, accountTypeOptions } from '@core/models/enums';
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

import { AccountListItem } from './account.models';
import { AccountService } from './account.service';

@Component({
  selector: 'fin-account-list',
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
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header heading="Chart of Accounts" [trail]="['Chart of Accounts']">
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> New account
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
          <label for="type">Account type</label>
          <select id="type" class="fin-select" [(ngModel)]="typeFilter" (change)="applyFilters()">
            <option [ngValue]="null">All types</option>
            @for (option of typeOptions; track option.value) {
              <option [ngValue]="option.value">{{ option.label }}</option>
            }
          </select>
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
        <button type="button" class="fin-btn fin-btn--ghost" (click)="resetFilters()">Reset</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading accounts..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No accounts match these filters"
          message="Clear the filters, or create the first account for this company."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Code</th>
                <th scope="col">Name</th>
                <th scope="col">Type</th>
                <th scope="col">Normal balance</th>
                <th scope="col">Status</th>
                <th scope="col"><span class="fin-visually-hidden">Actions</span></th>
              </tr>
            </thead>
            <tbody>
              @for (account of page().items; track account.id) {
                <tr>
                  <td class="fin-mono">{{ account.accountCode }}</td>
                  <td>{{ account.name }}</td>
                  <td>{{ typeLabel(account.accountType) }}</td>
                  <td class="fin-muted">{{ account.normalBalance === 0 ? 'Debit' : 'Credit' }}</td>
                  <td>
                    <fin-status-badge
                      [text]="account.isActive ? 'Active' : 'Inactive'"
                      [toneOverride]="account.isActive ? 'success' : 'neutral'"
                    />
                  </td>
                  <td>
                    <div class="fin-table__actions">
                      @if (canEdit()) {
                        <a class="fin-btn fin-btn--sm" [routerLink]="editRoute(account.id)">Edit</a>
                      }
                      @if (canApprove()) {
                        <button
                          type="button"
                          class="fin-btn fin-btn--sm"
                          [class.fin-btn--danger]="account.isActive"
                          (click)="toggleActive(account)"
                        >
                          {{ account.isActive ? 'Deactivate' : 'Activate' }}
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
export class AccountListComponent {
  private readonly accountService = inject(AccountService);
  private readonly confirmService = inject(ConfirmService);
  private readonly notifications = inject(NotificationService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<AccountListItem>>(emptyPage<AccountListItem>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly typeOptions = accountTypeOptions;
  protected readonly newRoute = AppRoutes.accountNew;
  protected readonly canEdit = this.auth.canEnterTransactions;
  protected readonly canApprove = this.auth.canApprove;

  protected search = '';
  protected typeFilter: AccountType | null = null;
  protected activeFilter: boolean | null = null;

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.accountService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        search: this.search,
        accountType: this.typeFilter,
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

  protected resetFilters(): void {
    this.search = '';
    this.typeFilter = null;
    this.activeFilter = null;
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

  protected typeLabel(type: AccountType): string {
    return accountTypeLabels[type];
  }

  protected editRoute(id: number): string {
    return AppRoutes.accountEdit(id);
  }

  protected async toggleActive(account: AccountListItem): Promise<void> {
    if (account.isActive) {
      const confirmed = await this.confirmService.askDestructive(
        `Deactivate ${account.accountCode}?`,
        `${account.name} will no longer be selectable on new transactions.`,
        'An account that already carries posted entries cannot be deactivated.',
      );

      if (!confirmed) {
        return;
      }
    }

    this.accountService.setActive(account.id, !account.isActive).subscribe({
      next: () => {
        this.notifications.success(
          `${account.accountCode} ${account.isActive ? 'deactivated' : 'activated'}.`,
        );
        this.load();
      },
      error: () => undefined,
    });
  }
}
