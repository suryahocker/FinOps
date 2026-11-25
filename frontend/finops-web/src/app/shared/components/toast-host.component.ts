import { ChangeDetectionStrategy, Component, inject } from '@angular/core';

import { NotificationService } from '@core/services/notification.service';

/** Renders transient feedback. Announced politely so screen readers hear the outcome. */
@Component({
  selector: 'fin-toast-host',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    <div class="fin-toast-host" role="status" aria-live="polite">
      @for (toast of notifications(); track toast.id) {
        <div class="fin-toast" [class]="'fin-toast--' + toast.tone">
          <div>
            <p class="fin-toast__message">{{ toast.message }}</p>
            @if (toast.detail) {
              <p class="fin-toast__detail">{{ toast.detail }}</p>
            }
          </div>
          <button type="button" class="fin-toast__close" (click)="dismiss(toast.id)" aria-label="Dismiss">
            &times;
          </button>
        </div>
      }
    </div>
  `,
  styles: [
    `
      .fin-toast-host {
        position: fixed;
        right: 1rem;
        bottom: 1rem;
        z-index: 120;
        display: flex;
        width: min(24rem, calc(100vw - 2rem));
        flex-direction: column;
        gap: 0.5rem;
      }

      .fin-toast {
        display: flex;
        gap: 0.75rem;
        align-items: flex-start;
        justify-content: space-between;
        padding: 0.75rem 0.875rem;
        border: 1px solid var(--border);
        border-left: 3px solid var(--muted-foreground);
        border-radius: var(--radius-sm);
        background: var(--card);
        box-shadow: var(--shadow-md);
      }

      .fin-toast--success {
        border-left-color: var(--success);
      }

      .fin-toast--error {
        border-left-color: var(--error);
      }

      .fin-toast--pending {
        border-left-color: var(--pending);
      }

      .fin-toast--info {
        border-left-color: var(--info);
      }

      .fin-toast__message {
        margin: 0;
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-toast__detail {
        margin: 0.25rem 0 0;
        color: var(--muted-foreground);
        font-size: 0.75rem;
      }

      .fin-toast__close {
        border: none;
        background: none;
        color: var(--muted-foreground);
        font-size: 1.125rem;
        line-height: 1;
        cursor: pointer;
      }
    `,
  ],
})
export class ToastHostComponent {
  private readonly notificationService = inject(NotificationService);

  protected readonly notifications = this.notificationService.notifications;

  protected dismiss(id: number): void {
    this.notificationService.dismiss(id);
  }
}
