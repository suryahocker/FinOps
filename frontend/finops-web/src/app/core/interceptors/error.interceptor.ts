import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, throwError } from 'rxjs';

import { AuthService } from '../auth/auth.service';
import { ErrorCodes } from '../models/problem-details';
import { NotificationService } from '../services/notification.service';
import { describeFieldErrors, toProblemDetails } from '../services/problem-details.util';

/**
 * One place where every failure becomes user-visible feedback. Validation failures are left to
 * the form that raised them; everything else is reported as a toast. The error is still
 * rethrown so the calling component can reset its own state.
 */
export const errorInterceptor: HttpInterceptorFn = (request, next) => {
  const notifications = inject(NotificationService);
  const auth = inject(AuthService);

  return next(request).pipe(
    catchError((error: unknown) => {
      const problem = toProblemDetails(error);

      switch (problem.code) {
        case ErrorCodes.validation:
          // The form renders these against the offending fields.
          break;

        case ErrorCodes.unauthorized:
          if (!request.url.includes('/auth/login')) {
            notifications.warn('Your session has ended. Please sign in again.');
            auth.logout();
          }
          break;

        case ErrorCodes.forbidden:
          notifications.error(problem.title);
          break;

        case ErrorCodes.conflict:
        case ErrorCodes.concurrency:
          notifications.warn(problem.title);
          break;

        default:
          notifications.error(problem.title, describeFieldErrors(problem) ?? problem.detail ?? undefined);
          break;
      }

      return throwError(() => problem);
    }),
  );
};
