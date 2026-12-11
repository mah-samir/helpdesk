import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';

/** Only signed-in users. */
export const signedInGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isSignedIn() || inject(Router).parseUrl('/login');
};

/** Agents and admins. Customers are sent to their own ticket list. */
export const staffGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isStaff() || inject(Router).parseUrl(auth.homeUrl());
};

export const adminGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return auth.isAdmin() || inject(Router).parseUrl(auth.homeUrl());
};

export const customerGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return (auth.isSignedIn() && !auth.isStaff()) || inject(Router).parseUrl(auth.homeUrl());
};

/** Sign-in pages: someone already signed in goes straight to their home page. */
export const signedOutGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  return !auth.isSignedIn() || inject(Router).parseUrl(auth.homeUrl());
};
