import { HttpErrorResponse } from '@angular/common/http';

/** Turns an ASP.NET Core ProblemDetails response into one readable line. */
export function problemMessage(err: unknown, fallback = 'Something went wrong. Please try again.'): string {
  if (!(err instanceof HttpErrorResponse)) return fallback;
  if (err.status === 0) return 'Cannot reach the server. Check your connection.';
  const body = err.error as { title?: string; errors?: Record<string, string[]> } | null;
  const details = body?.errors ? Object.values(body.errors).flat() : [];
  return details.length ? details.join(' ') : body?.title ?? fallback;
}
