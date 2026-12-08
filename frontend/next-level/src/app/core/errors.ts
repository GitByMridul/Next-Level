import { HttpErrorResponse } from '@angular/common/http';

interface ProblemDetails {
  title?: string;
  detail?: string;
  errors?: Record<string, string[]>;
}

/** Turns an HTTP error (ProblemDetails from the API) into one sentence a person can act on. */
export function errorMessage(error: unknown, fallback = 'Something went wrong. Try again.'): string {
  if (!(error instanceof HttpErrorResponse)) return fallback;
  if (error.status === 0) return "Can’t reach the server. Check that the API is running, then try again.";
  if (error.status === 429) return 'Too many attempts. Wait a minute, then try again.';

  const problem = error.error as ProblemDetails | null;
  if (problem?.errors) return Object.values(problem.errors).flat().join(' ');
  return problem?.detail ?? problem?.title ?? fallback;
}
