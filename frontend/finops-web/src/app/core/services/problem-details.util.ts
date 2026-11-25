import { HttpErrorResponse } from '@angular/common/http';

import { ErrorCodes, ProblemDetails } from '../models/problem-details';

/** Turns any HTTP failure into the ProblemDetails contract, including network failures. */
export const toProblemDetails = (error: unknown): ProblemDetails => {
  if (error instanceof HttpErrorResponse) {
    const body = error.error as Partial<ProblemDetails> | string | null;

    if (body && typeof body === 'object' && typeof body.title === 'string') {
      return {
        title: body.title,
        code: body.code ?? ErrorCodes.unexpected,
        status: body.status ?? error.status,
        detail: body.detail ?? null,
        traceId: body.traceId ?? null,
        errors: body.errors ?? null,
      };
    }

    if (error.status === 0) {
      return {
        title: 'The server could not be reached. Check that the API is running.',
        code: ErrorCodes.unexpected,
        status: 0,
      };
    }

    return {
      title: error.statusText || 'The request failed.',
      code: ErrorCodes.unexpected,
      status: error.status,
    };
  }

  return { title: 'The request failed.', code: ErrorCodes.unexpected, status: 0 };
};

/** Flattens the field-error dictionary into lines suitable for a toast. */
export const describeFieldErrors = (problem: ProblemDetails): string | undefined => {
  if (!problem.errors) {
    return undefined;
  }

  return Object.values(problem.errors)
    .flat()
    .filter((message, index, all) => all.indexOf(message) === index)
    .join(' ');
};
