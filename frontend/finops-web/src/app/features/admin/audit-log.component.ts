import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { PagedResult, emptyPage } from '@core/models/paged-result';
import { ProblemDetails } from '@core/models/problem-details';
import { PageHeaderComponent } from '@shared/components/page-header.component';
import { PaginatorComponent } from '@shared/components/paginator.component';
import { PanelComponent } from '@shared/components/panel.component';
import {
  EmptyStateComponent,
  ErrorStateComponent,
  LoadingStateComponent,
} from '@shared/components/state-views.component';
import { TimestampPipe } from '@shared/pipes/timestamp.pipe';

import { AuditLogEntry } from './admin.models';
import { AuditService } from './audit.service';

/** Read-only audit history. Nothing in the client can change an audit row. */
@Component({
  selector: 'fin-audit-log',
  standalone: true,
  imports: [
    FormsModule,
    PageHeaderComponent,
    PanelComponent,
    PaginatorComponent,
    LoadingStateComponent,
    EmptyStateComponent,
    ErrorStateComponent,
    TimestampPipe,
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <fin-page-header
      heading="Audit Log"
      [trail]="['Audit Log']"
      subheading="Every critical action, with the actor, the time and what changed."
    />

    <fin-panel [flush]="true">
      <div class="fin-filters fin-filters--padded">
        <div class="fin-field">
          <label for="entityType">Record type</label>
          <input id="entityType" class="fin-input" [(ngModel)]="entityType" placeholder="Journal" />
        </div>
        <div class="fin-field">
          <label for="action">Action</label>
          <input id="action" class="fin-input" [(ngModel)]="action" placeholder="Posted" />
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
        <fin-loading-state message="Loading the audit trail..." />
      } @else if (failure()) {
        <fin-error-state [message]="failure()!" (retry)="load()" />
      } @else if (page().items.length === 0) {
        <fin-empty-state title="No audit entries match these filters" />
      } @else {
        <div class="fin-table-wrap">
          <table class="fin-table">
            <thead>
              <tr>
                <th scope="col">When</th>
                <th scope="col">User</th>
                <th scope="col">Action</th>
                <th scope="col">Record</th>
                <th scope="col">Detail</th>
                <th scope="col">IP</th>
              </tr>
            </thead>
            <tbody>
              @for (entry of page().items; track entry.id) {
                <tr>
                  <td class="fin-nowrap">{{ entry.timestampUtc | finTimestamp }}</td>
                  <td>{{ entry.userName }}</td>
                  <td>{{ entry.action }}</td>
                  <td class="fin-muted">{{ entry.entityType }} {{ entry.entityId }}</td>
                  <td class="fin-detail-cell">{{ entry.newValues ?? entry.oldValues ?? '-' }}</td>
                  <td class="fin-muted">{{ entry.ipAddress ?? '-' }}</td>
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

      .fin-nowrap {
        white-space: nowrap;
      }

      .fin-detail-cell {
        max-width: 26rem;
        overflow: hidden;
        font-family: var(--font-mono);
        font-size: 0.6875rem;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
    `,
  ],
})
export class AuditLogComponent {
  private readonly auditService = inject(AuditService);

  protected readonly page = signal<PagedResult<AuditLogEntry>>(emptyPage<AuditLogEntry>());
  protected readonly loading = signal(true);
  protected readonly failure = signal<string | null>(null);

  protected entityType = '';
  protected action = '';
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

    this.auditService
      .list({
        page: this.currentPage,
        pageSize: this.currentPageSize,
        entityType: this.entityType,
        action: this.action,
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
}
