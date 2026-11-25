import { ChangeDetectionStrategy, Component, computed, input } from '@angular/core';

import { JournalStatus, journalStatusLabels } from '@core/models/enums';

type BadgeTone = 'success' | 'pending' | 'error' | 'info' | 'neutral';

/**
 * Status presentation for the whole application. The palette reserves green, amber, red and blue
 * for meaningful states, which is why only statuses use these colours.
 */
@Component({
  selector: 'fin-status-badge',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <span class="fin-badge" [class]="'fin-badge--' + tone()">
      <span class="fin-badge__dot" aria-hidden="true"></span>
      {{ label() }}
    </span>
  `,
  styles: [
    `
      .fin-badge {
        display: inline-flex;
        gap: 0.375rem;
        align-items: center;
        padding: 0.125rem 0.5rem;
        border: 1px solid;
        border-radius: var(--radius-pill);
        font-size: 0.6875rem;
        font-weight: 500;
        white-space: nowrap;
      }

      .fin-badge__dot {
        width: 0.375rem;
        height: 0.375rem;
        border-radius: 50%;
        background: currentcolor;
      }

      .fin-badge--success {
        border-color: rgb(22 163 74 / 20%);
        background: rgb(22 163 74 / 10%);
        color: var(--success);
      }

      .fin-badge--pending {
        border-color: rgb(217 119 6 / 25%);
        background: rgb(217 119 6 / 10%);
        color: var(--pending);
      }

      .fin-badge--error {
        border-color: rgb(220 38 38 / 20%);
        background: rgb(220 38 38 / 10%);
        color: var(--error);
      }

      .fin-badge--info {
        border-color: rgb(37 99 235 / 20%);
        background: rgb(37 99 235 / 10%);
        color: var(--info);
      }

      .fin-badge--neutral {
        border-color: var(--border);
        background: var(--muted);
        color: var(--muted-foreground);
      }
    `,
  ],
})
export class StatusBadgeComponent {
  readonly status = input<JournalStatus | null>(null);
  readonly text = input<string>('');
  readonly toneOverride = input<BadgeTone | null>(null);

  protected readonly label = computed(() => {
    const status = this.status();
    return status === null ? this.text() : journalStatusLabels[status];
  });

  protected readonly tone = computed<BadgeTone>(() => {
    const override = this.toneOverride();
    if (override) {
      return override;
    }

    switch (this.status()) {
      case JournalStatus.Posted:
        return 'success';
      case JournalStatus.Submitted:
        return 'pending';
      case JournalStatus.Approved:
        return 'info';
      case JournalStatus.Draft:
        return 'neutral';
      default:
        return 'neutral';
    }
  });
}
