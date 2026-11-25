import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';

/** Server-side paging control shared by every list screen. */
@Component({
  selector: 'fin-paginator',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (totalCount() > 0) {
      <div class="fin-paginator">
        <p class="fin-paginator__summary">
          Showing {{ firstRow() }}-{{ lastRow() }} of {{ totalCount() }}
        </p>
        <div class="fin-paginator__controls">
          <label class="fin-paginator__size">
            Rows
            <select
              class="fin-select"
              [value]="pageSize()"
              (change)="onPageSizeChange($event)"
              aria-label="Rows per page"
            >
              @for (size of pageSizes; track size) {
                <option [value]="size">{{ size }}</option>
              }
            </select>
          </label>
          <button
            type="button"
            class="fin-btn fin-btn--sm"
            [disabled]="page() <= 1"
            (click)="pageChange.emit(page() - 1)"
          >
            Previous
          </button>
          <span class="fin-paginator__page">Page {{ page() }} of {{ totalPages() || 1 }}</span>
          <button
            type="button"
            class="fin-btn fin-btn--sm"
            [disabled]="page() >= totalPages()"
            (click)="pageChange.emit(page() + 1)"
          >
            Next
          </button>
        </div>
      </div>
    }
  `,
  styles: [
    `
      .fin-paginator {
        display: flex;
        flex-wrap: wrap;
        gap: 0.75rem;
        align-items: center;
        justify-content: space-between;
        padding: 0.75rem 1.25rem;
        border-top: 1px solid var(--border);
      }

      .fin-paginator__summary,
      .fin-paginator__page {
        margin: 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }

      .fin-paginator__controls {
        display: flex;
        gap: 0.5rem;
        align-items: center;
      }

      .fin-paginator__size {
        display: flex;
        gap: 0.375rem;
        align-items: center;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }

      .fin-paginator__size .fin-select {
        width: auto;
        padding: 0.25rem 0.375rem;
        font-size: 0.75rem;
      }
    `,
  ],
})
export class PaginatorComponent {
  readonly page = input.required<number>();
  readonly pageSize = input.required<number>();
  readonly totalCount = input.required<number>();
  readonly totalPages = input.required<number>();

  readonly pageChange = output<number>();
  readonly pageSizeChange = output<number>();

  protected readonly pageSizes = [10, 25, 50, 100];

  protected readonly firstRow = computed(() => (this.page() - 1) * this.pageSize() + 1);

  protected readonly lastRow = computed(() =>
    Math.min(this.page() * this.pageSize(), this.totalCount()),
  );

  protected onPageSizeChange(event: Event): void {
    const value = Number((event.target as HTMLSelectElement).value);
    this.pageSizeChange.emit(value);
  }
}
