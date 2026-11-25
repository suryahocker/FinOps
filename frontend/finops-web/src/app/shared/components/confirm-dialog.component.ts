import { ChangeDetectionStrategy, Component, computed, effect, inject, signal } from '@angular/core';

import { ConfirmService } from '@core/services/confirm.service';

/**
 * The application's only modal. It handles plain confirmation, a mandatory reason (reject, void,
 * reopen a period) and a reason plus date (reversal). Escape cancels; focus starts on the dialog.
 */
@Component({
  selector: 'fin-confirm-dialog',
  standalone: true,
  changeDetection: ChangeDetectionStrategy.OnPush,
  template: `
    @if (request(); as dialog) {
      <div class="fin-backdrop" (click)="cancel()">
        <div
          class="fin-dialog"
          role="dialog"
          aria-modal="true"
          [attr.aria-labelledby]="titleId"
          tabindex="-1"
          (click)="$event.stopPropagation()"
          (keydown.escape)="cancel()"
        >
          <h2 [id]="titleId">{{ dialog.title }}</h2>
          <p class="fin-dialog__message">{{ dialog.message }}</p>

          @if (dialog.warning) {
            <p class="fin-dialog__warning">{{ dialog.warning }}</p>
          }

          @if (dialog.requireDate) {
            <label class="fin-field">
              <span>{{ dialog.dateLabel ?? 'Date' }}</span>
              <input
                class="fin-input"
                type="date"
                [value]="dateValue()"
                (input)="dateValue.set($any($event.target).value)"
              />
            </label>
          }

          @if (dialog.requireReason) {
            <label class="fin-field">
              <span>{{ dialog.reasonLabel ?? 'Reason' }}</span>
              <textarea
                class="fin-textarea"
                maxlength="500"
                [value]="reason()"
                (input)="reason.set($any($event.target).value)"
                placeholder="This is recorded in the audit trail."
              ></textarea>
              <span class="fin-field__hint">{{ reason().length }}/500</span>
            </label>
          }

          <div class="fin-dialog__actions">
            <button type="button" class="fin-btn" (click)="cancel()">
              {{ dialog.cancelLabel ?? 'Cancel' }}
            </button>
            <button
              type="button"
              class="fin-btn"
              [class.fin-btn--primary]="dialog.severity !== 'danger'"
              [class.fin-btn--danger]="dialog.severity === 'danger'"
              [disabled]="!canConfirm()"
              (click)="confirm()"
            >
              {{ dialog.confirmLabel ?? 'Confirm' }}
            </button>
          </div>
        </div>
      </div>
    }
  `,
  styles: [
    `
      .fin-backdrop {
        position: fixed;
        inset: 0;
        z-index: 100;
        display: flex;
        align-items: center;
        justify-content: center;
        padding: 1rem;
        background: rgb(20 45 78 / 45%);
      }

      .fin-dialog {
        display: flex;
        width: 100%;
        max-width: 28rem;
        flex-direction: column;
        gap: 0.875rem;
        padding: 1.5rem;
        border-radius: var(--radius-lg);
        background: var(--card);
        box-shadow: var(--shadow-lg);
      }

      h2 {
        font-size: 1.0625rem;
      }

      .fin-dialog__message {
        margin: 0;
        color: var(--foreground);
        font-size: 0.875rem;
      }

      .fin-dialog__warning {
        margin: 0;
        padding: 0.625rem 0.75rem;
        border: 1px solid rgb(220 38 38 / 25%);
        border-radius: var(--radius-sm);
        background: rgb(220 38 38 / 8%);
        color: var(--error);
        font-size: 0.8125rem;
        font-weight: 500;
      }

      .fin-dialog__actions {
        display: flex;
        gap: 0.5rem;
        justify-content: flex-end;
      }
    `,
  ],
})
export class ConfirmDialogComponent {
  private readonly confirmService = inject(ConfirmService);

  protected readonly titleId = 'fin-confirm-title';
  protected readonly reason = signal('');
  protected readonly dateValue = signal('');

  protected readonly request = computed(() => this.confirmService.current()?.request ?? null);

  protected readonly canConfirm = computed(() => {
    const dialog = this.request();
    if (!dialog) {
      return false;
    }

    if (dialog.requireReason && this.reason().trim().length === 0) {
      return false;
    }

    return !(dialog.requireDate && this.dateValue().length === 0);
  });

  constructor() {
    // Reset the inputs whenever a new dialog opens.
    effect(() => {
      const dialog = this.request();
      if (dialog) {
        this.reason.set('');
        this.dateValue.set(dialog.defaultDate ?? new Date().toISOString().slice(0, 10));
      }
    });
  }

  protected confirm(): void {
    this.confirmService.complete({
      confirmed: true,
      reason: this.reason().trim() || undefined,
      date: this.dateValue() || undefined,
    });
  }

  protected cancel(): void {
    this.confirmService.complete({ confirmed: false });
  }
}
