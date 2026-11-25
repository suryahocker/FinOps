import { Injectable, signal } from '@angular/core';

export type ConfirmSeverity = 'primary' | 'warning' | 'danger';

export interface ConfirmRequest {
  title: string;
  message: string;
  confirmLabel?: string;
  cancelLabel?: string;
  severity?: ConfirmSeverity;
  /** Shown as a highlighted warning strip, for irreversible actions. */
  warning?: string;
  /** When set, a reason is captured and returned; the confirm button stays disabled until it is given. */
  requireReason?: boolean;
  reasonLabel?: string;
  /** When set, a date is captured as well - used by the reversal dialog. */
  requireDate?: boolean;
  dateLabel?: string;
  defaultDate?: string;
}

export interface ConfirmResult {
  confirmed: boolean;
  reason?: string;
  date?: string;
}

interface PendingConfirm {
  request: ConfirmRequest;
  resolve: (result: ConfirmResult) => void;
}

/**
 * Confirmation is a service rather than a component call, so any screen can ask for one in a
 * single line and every dialog looks and behaves the same.
 */
@Injectable({ providedIn: 'root' })
export class ConfirmService {
  private readonly pending = signal<PendingConfirm | null>(null);

  readonly current = this.pending.asReadonly();

  ask(request: ConfirmRequest): Promise<ConfirmResult> {
    return new Promise<ConfirmResult>((resolve) => {
      this.pending.set({ request, resolve });
    });
  }

  /** Irreversible actions: posting, reversing, closing a period, deactivating a user. */
  askDestructive(title: string, message: string, warning?: string): Promise<boolean> {
    return this.ask({ title, message, warning, severity: 'danger', confirmLabel: 'Confirm' }).then(
      (result) => result.confirmed,
    );
  }

  askWithReason(title: string, message: string, reasonLabel = 'Reason'): Promise<ConfirmResult> {
    return this.ask({
      title,
      message,
      requireReason: true,
      reasonLabel,
      severity: 'danger',
      confirmLabel: 'Confirm',
    });
  }

  complete(result: ConfirmResult): void {
    const pending = this.pending();
    this.pending.set(null);
    pending?.resolve(result);
  }
}
