import { HttpErrorResponse } from '@angular/common/http';

/** RFC 7807 ProblemDetails as returned by the API for every error. */
export interface ProblemDetails {
  title?: string;
  status?: number;
  /** Validation errors keyed by JSON field name (400 only). */
  errors?: Record<string, string[]>;
}

export function problemOf(error: unknown): ProblemDetails | undefined {
  return error instanceof HttpErrorResponse && error.error !== null && typeof error.error === 'object'
    ? (error.error as ProblemDetails)
    : undefined;
}

/** User-facing message for a failed request: the server's title, or `fallback`. */
export function errorMessage(error: unknown, fallback: string): string {
  if (error instanceof HttpErrorResponse && error.status === 0) {
    return 'Сервер недоступний. Перевірте, чи запущено API.';
  }
  return problemOf(error)?.title ?? fallback;
}
