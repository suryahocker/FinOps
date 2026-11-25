import { Injectable, signal } from '@angular/core';

export type NotificationTone = 'success' | 'error' | 'info' | 'pending';

export interface Notification {
  id: number;
  tone: NotificationTone;
  message: string;
  detail?: string;
}

/**
 * Transient feedback. Success and failure are always a toast, never a dialog, so confirmation
 * dialogs stay reserved for decisions.
 */
@Injectable({ providedIn: 'root' })
export class NotificationService {
  private static readonly dismissAfterMs = 6000;

  private nextId = 1;
  private readonly items = signal<Notification[]>([]);

  readonly notifications = this.items.asReadonly();

  success(message: string, detail?: string): void {
    this.push('success', message, detail);
  }

  error(message: string, detail?: string): void {
    this.push('error', message, detail);
  }

  info(message: string, detail?: string): void {
    this.push('info', message, detail);
  }

  warn(message: string, detail?: string): void {
    this.push('pending', message, detail);
  }

  dismiss(id: number): void {
    this.items.update((current) => current.filter((item) => item.id !== id));
  }

  private push(tone: NotificationTone, message: string, detail?: string): void {
    const id = this.nextId++;
    this.items.update((current) => [...current, { id, tone, message, detail }]);

    setTimeout(() => this.dismiss(id), NotificationService.dismissAfterMs);
  }
}
