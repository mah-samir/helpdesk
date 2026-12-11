import { HttpErrorResponse, HttpInterceptorFn, HttpRequest } from '@angular/common/http';
import { inject } from '@angular/core';
import { catchError, switchMap, throwError } from 'rxjs';
import { LanguageService } from '../i18n/language.service';
import { AuthService } from './auth.service';

const AUTH_ENDPOINTS = [
  '/api/auth/login',
  '/api/auth/refresh',
  '/api/auth/register',
  '/api/auth/accept-invitation',
];

/**
 * Adds the access token and the user's language to API calls. When the API answers 401 because
 * the short-lived access token expired, it refreshes once and retries the original call.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (!req.url.startsWith('/api/')) {
    return next(req);
  }

  const auth = inject(AuthService);
  const language = inject(LanguageService);
  const withHeaders = (request: HttpRequest<unknown>, token: string | null) =>
    request.clone({
      withCredentials: true,
      setHeaders: {
        'Accept-Language': language.current(),
        ...(token ? { Authorization: `Bearer ${token}` } : {}),
      },
    });

  const isAuthCall = AUTH_ENDPOINTS.some((url) => req.url.startsWith(url));

  return next(withHeaders(req, auth.accessToken())).pipe(
    catchError((error: unknown) => {
      if (
        !(error instanceof HttpErrorResponse) ||
        error.status !== 401 ||
        isAuthCall ||
        !auth.isSignedIn()
      ) {
        return throwError(() => error);
      }

      return auth.refresh().pipe(
        switchMap((token) => {
          if (!token) {
            auth.signOutLocally();
            return throwError(() => error);
          }
          return next(withHeaders(req, token));
        }),
      );
    }),
  );
};
