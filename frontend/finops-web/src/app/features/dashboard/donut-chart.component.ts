import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { MoneyPipe } from '@shared/pipes/money.pipe';

import { ExpenseCategory } from './dashboard.models';

interface Slice {
  category: ExpenseCategory;
  colour: string;
  dashArray: string;
  dashOffset: number;
  percent: number;
}

/**
 * Expense composition. Each slice is a stroked circle segment, which avoids arc arithmetic and
 * keeps the markup readable. The legend carries the label, percentage and amount as text, so the
 * chart never depends on colour alone.
 */
@Component({
  selector: 'fin-donut-chart',
  standalone: true,
  imports: [MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-donut">
      <svg viewBox="0 0 120 120" class="fin-donut__svg" role="img" aria-label="Expense breakdown">
        <circle cx="60" cy="60" [attr.r]="radius" class="fin-donut__track" />
        @for (slice of slices(); track slice.category.accountCode) {
          <circle
            cx="60"
            cy="60"
            [attr.r]="radius"
            [attr.stroke]="slice.colour"
            [attr.stroke-dasharray]="slice.dashArray"
            [attr.stroke-dashoffset]="slice.dashOffset"
            class="fin-donut__slice"
          >
            <title>{{ slice.category.label }}: {{ slice.category.amount | finMoney }}</title>
          </circle>
        }
        <text x="60" y="56" class="fin-donut__total">{{ total() | finMoney }}</text>
        <text x="60" y="70" class="fin-donut__caption">Total expenses</text>
      </svg>

      <ul class="fin-donut__legend">
        @for (slice of slices(); track slice.category.accountCode) {
          <li>
            <span class="fin-donut__swatch" [style.background]="slice.colour" aria-hidden="true"></span>
            <span class="fin-donut__label">{{ slice.category.label }}</span>
            <span class="fin-muted">{{ slice.percent.toFixed(1) }}%</span>
            <span class="fin-numeric">{{ slice.category.amount | finMoney }}</span>
          </li>
        }
      </ul>
    </div>
  `,
  styles: [
    `
      .fin-donut {
        display: flex;
        flex-wrap: wrap;
        gap: 1.5rem;
        align-items: center;
        justify-content: center;
      }

      .fin-donut__svg {
        width: 10rem;
        height: 10rem;
        transform: rotate(-90deg);
      }

      .fin-donut__track {
        fill: none;
        stroke: var(--muted);
        stroke-width: 14;
      }

      .fin-donut__slice {
        fill: none;
        stroke-width: 14;
      }

      .fin-donut__total,
      .fin-donut__caption {
        text-anchor: middle;
        transform: rotate(90deg);
        transform-origin: 60px 60px;
      }

      .fin-donut__total {
        fill: var(--navy);
        font-size: 11px;
        font-weight: 600;
      }

      .fin-donut__caption {
        fill: var(--muted-foreground);
        font-size: 6px;
      }

      .fin-donut__legend {
        display: flex;
        min-width: 15rem;
        flex: 1;
        flex-direction: column;
        gap: 0.5rem;
        margin: 0;
        padding: 0;
        list-style: none;
      }

      .fin-donut__legend li {
        display: grid;
        gap: 0.5rem;
        align-items: center;
        font-size: 0.8125rem;
        grid-template-columns: 0.625rem 1fr auto auto;
      }

      .fin-donut__swatch {
        width: 0.625rem;
        height: 0.625rem;
        border-radius: 2px;
      }

      .fin-donut__label {
        overflow: hidden;
        text-overflow: ellipsis;
        white-space: nowrap;
      }
    `,
  ],
})
export class DonutChartComponent {
  readonly data = input.required<ExpenseCategory[]>();

  protected readonly radius = 46;

  private readonly circumference = 2 * Math.PI * 46;

  private readonly palette = [
    'var(--chart-1)',
    'var(--chart-2)',
    'var(--chart-3)',
    'var(--chart-4)',
    'var(--chart-5)',
  ];

  protected readonly total = computed(() =>
    this.data().reduce((sum, category) => sum + category.amount, 0),
  );

  protected readonly slices = computed<Slice[]>(() => {
    const total = this.total();
    if (total <= 0) {
      return [];
    }

    let consumed = 0;

    return this.data().map((category, index) => {
      const fraction = category.amount / total;
      const length = fraction * this.circumference;
      const slice: Slice = {
        category,
        colour: this.palette[index % this.palette.length] ?? 'var(--chart-5)',
        dashArray: `${length} ${this.circumference - length}`,
        dashOffset: -consumed,
        percent: fraction * 100,
      };

      consumed += length;

      return slice;
    });
  });
}
