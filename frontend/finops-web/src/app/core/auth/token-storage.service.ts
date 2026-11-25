import { Injectable } from '@angular/core';

import { StoredSession } from './auth.models';

/**
 * Persists the session so a page refresh does not sign the user out. Every access is guarded:
 * storage can be unavailable or hold stale data from an older version of the app.
 */
@Injectable({ providedIn: 'root' })
export class TokenStorageService {
  private static readonly storageKey = 'finops.session';

  read(): StoredSession | null {
    try {
      const raw = localStorage.getItem(TokenStorageService.storageKey);
      if (!raw) {
        return null;
      }

      const session = JSON.parse(raw) as Partial<StoredSession>;
      if (!session.token || !session.user || !session.expiresAtUtc) {
        return null;
      }

      return this.isExpired(session.expiresAtUtc) ? null : (session as StoredSession);
    } catch {
      return null;
    }
  }

  write(session: StoredSession): void {
    try {
      localStorage.setItem(TokenStorageService.storageKey, JSON.stringify(session));
    } catch {
      // A private window can refuse storage; the session then lasts for this tab only.
    }
  }

  clear(): void {
    try {
      localStorage.removeItem(TokenStorageService.storageKey);
    } catch {
      // Nothing to do: the in-memory session is cleared by the caller regardless.
    }
  }

  private isExpired(expiresAtUtc: string): boolean {
    const expiry = Date.parse(expiresAtUtc);
    return Number.isNaN(expiry) || expiry <= Date.now();
  }
}
