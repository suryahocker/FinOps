import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';

import { AppRoutes } from '../constants/app-routes';
import { RoleName } from '../constants/roles';
import { NotificationService } from '../services/notification.service';
import { AuthService } from './auth.service';

/**
 * Keeps unauthenticated users out of the application shell. This is a navigation convenience,
 * not a security boundary: the API authorises every request independently.
 */
export const authGuard: CanActivateFn = (_route, state) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  if (auth.isAuthenticated()) {
    return true;
  }

  return router.createUrlTree([AppRoutes.login], { queryParams: { returnUrl: state.url } });
};

/** Keeps a signed-in user away from the login page. */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);

  return auth.isAuthenticated() ? router.createUrlTree([AppRoutes.dashboard]) : true;
};

/** Role check for a route. The server enforces the same rule on every endpoint. */
export const roleGuard =
  (...roles: RoleName[]): CanActivateFn =>
  () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const notifications = inject(NotificationService);

    if (auth.hasAnyRole(roles)) {
      return true;
    }

    notifications.error('You do not have permission to open that screen.');

    return router.createUrlTree([AppRoutes.dashboard]);
  };
