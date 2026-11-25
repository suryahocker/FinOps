import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { MoneyPipe } from '@shared/pipes/money.pipe';

import { MonthlyMovement } from './dashboard.models';

interface Bar {
  x: number;
  y: number;
  height: number;
  value: number;
  series: 'revenue' | 'expenses';
  label: string;
}

/**
 * Revenue against expenses, drawn as inline SVG. A hidden data table carries the same numbers,
 * because a canvas or SVG chart on its own is not readable by assistive technology.
 */
@Component({
  selector: 'fin-bar-chart',
  standalone: true,
  imports: [MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-chart">
      <svg
        [attr.viewBox]="'0 0 ' + width + ' ' + height"
        preserveAspectRatio="none"
        class="fin-chart__svg"
        role="img"
        [attr.aria-label]="ariaLabel()"
      >
        @for (line of gridLines(); track line.y) {
          <line [attr.x1]="padding.left" [attr.x2]="width - padding.right"
                [attr.y1]="line.y" [attr.y2]="line.y" class="fin-chart__grid" />
        }

        @for (bar of bars(); track bar.series + bar.label) {
          <rect
            [attr.x]="bar.x"
            [attr.y]="bar.y"
            [attr.width]="barWidth"
            [attr.height]="bar.height"
            [attr.rx]="2"
            [class]="'fin-chart__bar fin-chart__bar--' + bar.series"
          >
            <title>{{ bar.label }} {{ bar.series }}: {{ bar.value | finMoney }}</title>
          </rect>
        }

        <line [attr.x1]="padding.left" [attr.x2]="width - padding.right"
              [attr.y1]="height - padding.bottom" [attr.y2]="height - padding.bottom"
              class="fin-chart__axis" />
      </svg>

      <div class="fin-chart__labels">
        @for (point of data(); track point.month) {
          <span>{{ point.month }}</span>
        }
      </div>

      <div class="fin-chart__legend">
        <span class="fin-chart__key fin-chart__key--revenue">Revenue</span>
        <span class="fin-chart__key fin-chart__key--expenses">Expenses</span>
      </div>

      <table class="fin-visually-hidden">
        <caption>Monthly revenue and expenses</caption>
        <thead>
          <tr><th>Month</th><th>Revenue</th><th>Expenses</th></tr>
        </thead>
        <tbody>
          @for (point of data(); track point.month) {
            <tr>
              <td>{{ point.month }}</td>
              <td>{{ point.revenue | finMoney }}</td>
              <td>{{ point.expenses | finMoney }}</td>
            </tr>
          }
        </tbody>
      </table>
    </div>
  `,
  styles: [
    `
      .fin-chart__svg {
        width: 100%;
        height: 14rem;
      }

      .fin-chart__grid {
        stroke: var(--border);
        stroke-dasharray: 3 3;
        stroke-width: 1;
      }

      .fin-chart__axis {
        stroke: var(--border);
        stroke-width: 1;
      }

      .fin-chart__bar--revenue {
        fill: var(--teal);
      }

      .fin-chart__bar--expenses {
        fill: var(--navy);
      }

      .fin-chart__labels {
        display: flex;
        justify-content: space-around;
        padding: 0.375rem 0 0;
        color: var(--muted-foreground);
        font-size: 0.6875rem;
      }

      .fin-chart__legend {
        display: flex;
        gap: 1rem;
        justify-content: center;
        padding-top: 0.5rem;
      }

      .fin-chart__key {
        display: inline-flex;
        gap: 0.375rem;
        align-items: center;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }

      .fin-chart__key::before {
        width: 0.625rem;
        height: 0.625rem;
        border-radius: 2px;
        content: '';
      }

      .fin-chart__key--revenue::before {
        background: var(--teal);
      }

      .fin-chart__key--expenses::before {
        background: var(--navy);
      }
    `,
  ],
})
export class BarChartComponent {
  readonly data = input.required<MonthlyMovement[]>();

  protected readonly width = 640;
  protected readonly height = 240;
  protected readonly padding = { top: 12, right: 8, bottom: 20, left: 8 };
  protected readonly barWidth = 14;

  private readonly maxValue = computed(() => {
    const values = this.data().flatMap((point) => [point.revenue, point.expenses]);
    const max = Math.max(0, ...values);

    // A flat zero series would divide by zero; show an empty axis instead.
    return max === 0 ? 1 : max;
  });

  protected readonly gridLines = computed(() => {
    const plotHeight = this.height - this.padding.top - this.padding.bottom;

    return [0, 0.25, 0.5, 0.75, 1].map((fraction) => ({
      y: this.padding.top + plotHeight * fraction,
    }));
  });

  protected readonly bars = computed<Bar[]>(() => {
    const points = this.data();
    if (points.length === 0) {
      return [];
    }

    const plotWidth = this.width - this.padding.left - this.padding.right;
    const plotHeight = this.height - this.padding.top - this.padding.bottom;
    const slot = plotWidth / points.length;
    const baseline = this.height - this.padding.bottom;
    const max = this.maxValue();

    return points.flatMap((point, index) => {
      const centre = this.padding.left + slot * index + slot / 2;

      return (['revenue', 'expenses'] as const).map((series, seriesIndex) => {
        const value = Math.max(0, series === 'revenue' ? point.revenue : point.expenses);
        const barHeight = (value / max) * plotHeight;
        const offset = seriesIndex === 0 ? -this.barWidth - 2 : 2;

        return {
          x: centre + offset,
          y: baseline - barHeight,
          height: barHeight,
          value,
          series,
          label: point.month,
        };
      });
    });
  });

  protected readonly ariaLabel = computed(
    () => `Revenue and expenses for the last ${this.data().length} months.`,
  );
}
