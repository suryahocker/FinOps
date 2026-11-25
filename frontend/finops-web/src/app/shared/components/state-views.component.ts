import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

/** The four list and page states required by the BRD, implemented once. */
@Component({
  selector: 'fin-loading-state',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-state" role="status" aria-live="polite">
      <span class="fin-spinner" aria-hidden="true"></span>
      <p>{{ message() }}</p>
    </div>
  `,
  styles: [
    `
      .fin-state {
        display: flex;
        flex-direction: column;
        gap: 0.75rem;
        align-items: center;
        padding: 2.5rem 1rem;
        color: var(--muted-foreground);
      }

      .fin-spinner {
        width: 1.5rem;
        height: 1.5rem;
        border: 2px solid var(--border);
        border-top-color: var(--teal);
        border-radius: 50%;
        animation: fin-spin 700ms linear infinite;
      }

      p {
        margin: 0;
        font-size: 0.8125rem;
      }

      @keyframes fin-spin {
        to {
          transform: rotate(360deg);
        }
      }

      @media (prefers-reduced-motion: reduce) {
        .fin-spinner {
          animation-duration: 2s;
        }
      }
    `,
  ],
})
export class LoadingStateComponent {
  readonly message = input('Loading...');
}

@Component({
  selector: 'fin-empty-state',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-state">
      <p class="fin-state__title">{{ title() }}</p>
      @if (message()) {
        <p class="fin-state__message">{{ message() }}</p>
      }
      <ng-content />
    </div>
  `,
  styles: [
    `
      .fin-state {
        display: flex;
        flex-direction: column;
        gap: 0.5rem;
        align-items: center;
        padding: 2.5rem 1rem;
        text-align: center;
      }

      .fin-state__title {
        margin: 0;
        color: var(--navy);
        font-weight: 600;
      }

      .fin-state__message {
        max-width: 28rem;
        margin: 0;
        color: var(--muted-foreground);
        font-size: 0.8125rem;
      }
    `,
  ],
})
export class EmptyStateComponent {
  readonly title = input('Nothing to show');
  readonly message = input('');
}

@Component({
  selector: 'fin-error-state',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-state" role="alert">
      <p class="fin-state__title">{{ title() }}</p>
      @if (message()) {
        <p class="fin-state__message">{{ message() }}</p>
      }
      <button type="button" class="fin-btn fin-btn--sm" (click)="retry.emit()">Try again</button>
    </div>
  `,
  styles: [
    `
      .fin-state {
        display: flex;
        flex-direction: column;
        gap: 0.5rem;
        align-items: center;
        padding: 2.5rem 1rem;
        text-align: center;
      }

      .fin-state__title {
        margin: 0;
        color: var(--error);
        font-weight: 600;
      }

      .fin-state__message {
        max-width: 28rem;
        margin: 0;
        color: var(--muted-foreground);
        font-size: 0.8125rem;
      }
    `,
  ],
})
export class ErrorStateComponent {
  readonly title = input('That did not load');
  readonly message = input('');
  readonly retry = output<void>();
}
