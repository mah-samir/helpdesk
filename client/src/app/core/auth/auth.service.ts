import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, catchError, finalize, map, of, shareReplay, tap } from 'rxjs';
import { CurrentUser, Role, Session } from '../api/models';

const STAFF: Role[] = ['Admin', 'Agent'];
const LAST_PORTAL_KEY = 'hd.portal';

/**
 * Holds the signed-in session. The access token lives only in memory; the refresh token is an
 * HttpOnly cookie the browser sends to /api/auth, so page scripts can never read it.
 */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  private readonly session = signal<Session | null>(null);
  private refreshInFlight: Observable<string | null> | null = null;

  readonly user = computed<CurrentUser | null>(() => this.session()?.user ?? null);
  readonly isSignedIn = computed(() => this.session() !== null);
  readonly isStaff = computed(() => STAFF.includes(this.user()?.role as Role));
  readonly isAdmin = computed(() => this.user()?.role === 'Admin');

  accessToken(): string | null {
    return this.session()?.accessToken ?? null;
  }

  login(email: string, password: string) {
    return this.start('/api/auth/login', { email, password });
  }

  registerCompany(body: {
    companyName: string;
    slug: string;
    fullName: string;
    email: string;
    password: string;
  }) {
    return this.start('/api/auth/register-company', body);
  }

  registerCustomer(body: {
    tenantSlug: string;
    fullName: string;
    email: string;
    password: string;
  }) {
    return this.start('/api/auth/register-customer', body);
  }

  acceptInvitation(body: { token: string; fullName: string; password: string }) {
    return this.start('/api/auth/accept-invitation', body);
  }

  /**
   * Swaps the refresh cookie for a new access token. Calls made at the same moment share one
   * request, because the server rotates the cookie and would treat a second use as theft.
   */
  refresh(): Observable<string | null> {
    this.refreshInFlight ??= this.http.post<Session>('/api/auth/refresh', {}).pipe(
      tap((session) => this.setSession(session)),
      map((session) => session.accessToken),
      catchError(() => {
        this.session.set(null);
        return of(null);
      }),
      finalize(() => (this.refreshInFlight = null)),
      shareReplay(1),
    );
    return this.refreshInFlight;
  }

  logout() {
    const portal = this.isStaff() ? null : this.user()?.tenantSlug;
    return this.http.post('/api/auth/logout', {}).pipe(
      catchError(() => of(null)),
      tap(() => {
        this.session.set(null);
        void this.router.navigate(portal ? ['/portal', portal] : ['/login']);
      }),
    );
  }

  /** Called when the API refuses a refresh: forget the session and send the user to sign in. */
  signOutLocally() {
    const portal = localStorage.getItem(LAST_PORTAL_KEY);
    this.session.set(null);
    void this.router.navigate(portal ? ['/portal', portal] : ['/login']);
  }

  /** Where a user lands after signing in. */
  homeUrl(): string {
    if (!this.user()) return '/login';
    return this.isStaff() ? '/tickets' : '/my-tickets';
  }

  private start(url: string, body: object) {
    return this.http.post<Session>(url, body).pipe(tap((session) => this.setSession(session)));
  }

  private setSession(session: Session) {
    this.session.set(session);
    if (session.user.role === 'Customer') {
      localStorage.setItem(LAST_PORTAL_KEY, session.user.tenantSlug);
    }
  }
}
