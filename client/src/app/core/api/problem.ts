import { HttpErrorResponse } from '@angular/common/http';
import { ApiProblem } from './models';

/** Pulls the API's problem details out of an HTTP error, or makes a generic one. */
export function toProblem(error: unknown): ApiProblem {
  if (error instanceof HttpErrorResponse && error.error && typeof error.error === 'object') {
    return { status: error.status, ...(error.error as Partial<ApiProblem>) } as ApiProblem;
  }
  return { status: error instanceof HttpErrorResponse ? error.status : 0, title: 'errors.network' };
}

/** First validation message for a field, if the API sent one. Keys are camelCase. */
export function fieldError(problem: ApiProblem | null, field: string): string | null {
  return problem?.errors?.[field]?.[0] ?? null;
}
