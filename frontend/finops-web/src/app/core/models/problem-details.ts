/** Mirrors the API's ApiErrorResponse. Every failure arrives in this shape. */
export interface ProblemDetails {
  title: string;
  code: string;
  status: number;
  detail?: string | null;
  traceId?: string | null;
  errors?: Record<string, string[]> | null;
}

export const ErrorCodes = {
  validation: 'validation_failed',
  notFound: 'not_found',
  conflict: 'conflict',
  businessRule: 'business_rule_violated',
  forbidden: 'forbidden',
  unauthorized: 'unauthorized',
  concurrency: 'concurrency_conflict',
  unexpected: 'unexpected_error',
} as const;
