import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { MoneyPipe } from '../pipes/money.pipe';

/**
 * A dashboard metric. The favourability colour follows the metric's own direction, which the
 * server states per KPI rather than the client guessing.
 */
@Component({
  selector: 'fin-kpi-card',
  standalone: true,
  imports: [MoneyPipe],
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <article class="fin-kpi" [style.--kpi-accent]="accent()">
      <span class="fin-kpi__accent" aria-hidden="true"></span>
      <h3>{{ title() }}</h3>
      <p class="fin-kpi__amount">{{ currencyCode() }} {{ amount() | finMoney }}</p>
      @if (changePercent() !== null) {
        <p class="fin-kpi__change" [class.fin-kpi__change--good]="isFavourable()"
           [class.fin-kpi__change--bad]="!isFavourable()">
          {{ changeLabel() }}
          <span class="fin-visually-hidden">{{ isFavourable() ? '(favourable)' : '(unfavourable)' }}</span>
          <span class="fin-kpi__caption">vs. previous month</span>
        </p>
      } @else {
        <p class="fin-kpi__change fin-kpi__change--none">No comparison available</p>
      }
    </article>
  `,
  styles: [
    `
      .fin-kpi {
        position: relative;
        overflow: hidden;
        padding: 1.125rem 1.25rem;
        border: 1px solid var(--border);
        border-radius: var(--radius);
        background: var(--card);
        box-shadow: var(--shadow-sm);
      }

      .fin-kpi__accent {
        position: absolute;
        top: 0;
        left: 0;
        width: 100%;
        height: 3px;
        background: var(--kpi-accent, var(--teal));
      }

      h3 {
        margin: 0;
        color: var(--muted-foreground);
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-kpi__amount {
        margin: 0.5rem 0 0;
        color: var(--navy);
        font-size: 1.5rem;
        font-variant-numeric: tabular-nums;
        font-weight: 600;
        letter-spacing: -0.01em;
      }

      .fin-kpi__change {
        display: flex;
        flex-wrap: wrap;
        gap: 0.375rem;
        align-items: center;
        margin: 0.625rem 0 0;
        font-size: 0.75rem;
        font-weight: 600;
      }

      .fin-kpi__change--good {
        color: var(--success);
      }

      .fin-kpi__change--bad {
        color: var(--error);
      }

      .fin-kpi__change--none {
        color: var(--muted-foreground);
        font-weight: 400;
      }

      .fin-kpi__caption {
        color: var(--muted-foreground);
        font-weight: 400;
      }
    `,
  ],
})
export class KpiCardComponent {
  readonly title = input.required<string>();
  readonly amount = input.required<number>();
  readonly currencyCode = input('USD');
  readonly changePercent = input<number | null>(null);
  readonly increaseIsFavourable = input(true);
  readonly accent = input('var(--teal)');

  protected readonly isFavourable = computed(() => {
    const change = this.changePercent();
    if (change === null) {
      return true;
    }

    return change >= 0 === this.increaseIsFavourable();
  });

  protected readonly changeLabel = computed(() => {
    const change = this.changePercent();
    if (change === null) {
      return '';
    }

    const arrow = change >= 0 ? '\u2191' : '\u2193';

    return `${arrow} ${Math.abs(change).toFixed(1)}%`;
  });
}
