import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';

import { ApiPaths } from '../constants/api-paths';
import { AppRoutes } from '../constants/app-routes';
import { RoleName, Roles } from '../constants/roles';
import { ApiService } from '../services/api.service';
import { ChangePasswordRequest, CurrentUser, LoginRequest, LoginResponse } from './auth.models';
import { TokenStorageService } from './token-storage.service';

/**
 * Session state for the whole client. Exposed as signals so templates react without manual
 * subscriptions, and guards can read the current value synchronously.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly api = inject(ApiService);
  private readonly storage = inject(TokenStorageService);
  private readonly router = inject(Router);

  private readonly session = signal(this.storage.read());

  readonly currentUser = computed<CurrentUser | null>(() => this.session()?.user ?? null);
  readonly isAuthenticated = computed(() => this.session() !== null);
  readonly roles = computed<RoleName[]>(() => this.session()?.user.roles ?? []);

  readonly canEnterTransactions = computed(
    () => this.hasAnyRole([Roles.controller, Roles.accountant]),
  );

  readonly canApprove = computed(() => this.hasAnyRole([Roles.controller]));
  readonly isAdmin = computed(() => this.hasAnyRole([Roles.admin]));

  get token(): string | null {
    return this.session()?.token ?? null;
  }

  login(request: LoginRequest): Observable<LoginResponse> {
    return this.api.post<LoginResponse>(ApiPaths.auth.login, request).pipe(
      tap((response) => {
        const session = {
          token: response.token,
          expiresAtUtc: response.expiresAtUtc,
          user: response.user,
        };

        this.storage.write(session);
        this.session.set(session);
      }),
    );
  }

  changePassword(request: ChangePasswordRequest): Observable<void> {
    return this.api.post<void>(ApiPaths.auth.changePassword, request);
  }

  /** Clears the session locally and tells the server, so the sign-out is audited. */
  logout(redirectToLogin = true): void {
    if (this.isAuthenticated()) {
      this.api.post<void>(ApiPaths.auth.logout).subscribe({
        next: () => undefined,
        error: () => undefined,
      });
    }

    this.storage.clear();
    this.session.set(null);

    if (redirectToLogin) {
      void this.router.navigate([AppRoutes.login]);
    }
  }

  hasAnyRole(roles: readonly RoleName[]): boolean {
    const current = this.roles();
    return roles.some((role) => current.includes(role));
  }
}
