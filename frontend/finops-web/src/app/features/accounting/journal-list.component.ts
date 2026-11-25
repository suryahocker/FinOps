import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';

import { AuthService } from '@core/auth/auth.service';
import { AppRoutes } from '@core/constants/app-routes';
import { JournalStatus, journalSourceLabels, journalStatusOptions } from '@core/models/enums';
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

import { JournalListItem } from './journal.models';
import { JournalService } from './journal.service';

@Component({
  selector: 'fin-journal-list',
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
    <fin-page-header heading="Journal Entries" [trail]="['Journal Entries']">
      @if (canEdit()) {
        <a headerActions class="fin-btn fin-btn--primary" [routerLink]="newRoute">
          <fin-icon name="plus" [size]="15" /> New journal
        </a>
      }
    </fin-page-header>

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded">
        <div class="fin-field">
          <label for="reference">Search</label>
          <input
            id="reference"
            class="fin-input"
            type="search"
            placeholder="Number, reference or description"
            [(ngModel)]="reference"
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
        <button type="button" class="fin-btn fin-btn--ghost" (click)="resetFilters()">Reset</button>
      </div>

      @if (loading()) {
        <fin-loading-state message="Loading journals..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state
          title="No journals match these filters"
          message="Create a journal entry, or widen the date range."
        />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">Number</th>
                <th scope="col">Date</th>
                <th scope="col">Description</th>
                <th scope="col">Source</th>
                <th scope="col">Created by</th>
                <th scope="col" class="fin-numeric">Amount</th>
                <th scope="col">Status</th>
              </tr>
            </thead>
            <tbody>
              @for (journal of page().items; track journal.id) {
                <tr>
                  <td class="fin-mono">
                    <a [routerLink]="detailRoute(journal.id)">{{ journal.journalNumber }}</a>
                  </td>
                  <td>{{ journal.journalDate | finDate }}</td>
                  <td>
                    {{ journal.description }}
                    @if (journal.isReversed) {
                      <span class="fin-reversed">reversed</span>
                    }
                  </td>
                  <td class="fin-muted">{{ sourceLabel(journal) }}</td>
                  <td class="fin-muted">{{ journal.createdByName ?? '-' }}</td>
                  <td class="fin-numeric">{{ journal.amount | finMoney }}</td>
                  <td><fin-status-badge [status]="journal.status" /></td>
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

      .fin-reversed {
        margin-left: 0.375rem;
        padding: 0.0625rem 0.3125rem;
        border-radius: var(--radius-pill);
        background: var(--muted);
        color: var(--muted-foreground);
        font-size: 0.625rem;
        text-transform: uppercase;
      }
    `,
  ],
})
export class JournalListComponent {
  private readonly journalService = inject(JournalService);
  private readonly auth = inject(AuthService);

  protected readonly page = signal<PagedResult<JournalListItem>>(emptyPage<JournalListItem>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected readonly statusOptions = journalStatusOptions;
  protected readonly newRoute = AppRoutes.journalNew;
  protected readonly canEdit = this.auth.canEnterTransactions;

  protected reference = '';
  protected status: JournalStatus | null = null;
  protected fromDate = '';
  protected toDate = '';

  private currentPage = 1;
  private currentPageSize = 25;

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.failure.set(null);

    this.journalService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        reference: this.reference,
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

  protected resetFilters(): void {
    this.reference = '';
    this.status = null;
    this.fromDate = '';
    this.toDate = '';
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
    return AppRoutes.journalDetail(id);
  }

  protected sourceLabel(journal: JournalListItem): string {
    return journalSourceLabels[journal.source];
  }
}
