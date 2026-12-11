import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  Router,
  RouterStateSnapshot,
  UrlTree,
  provideRouter,
} from '@angular/router';
import { Role } from '../api/models';
import { session } from '../../../testing/fakes';
import { AuthService } from './auth.service';
import { adminGuard, customerGuard, signedInGuard, signedOutGuard, staffGuard } from './guards';

describe('route guards', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    });
    localStorage.clear();
  });

  function signInAs(role: Role) {
    TestBed.inject(AuthService).login('x@acme.test', 'Secret123').subscribe();
    TestBed.inject(HttpTestingController).expectOne('/api/auth/login').flush(session(role));
  }

  function run(guard: typeof staffGuard): true | string {
    const result = TestBed.runInInjectionContext(() =>
      guard({} as ActivatedRouteSnapshot, {} as RouterStateSnapshot),
    );
    return result instanceof UrlTree
      ? TestBed.inject(Router).serializeUrl(result)
      : (result as true);
  }

  it('sends signed-out visitors to the sign-in page', () => {
    expect(run(signedInGuard)).toBe('/login');
    expect(run(signedOutGuard)).toBe(true);
  });

  it('lets agents into the queue but not the admin pages', () => {
    signInAs('Agent');
    expect(run(staffGuard)).toBe(true);
    expect(run(adminGuard)).toBe('/tickets');
    expect(run(customerGuard)).toBe('/tickets');
  });

  it('lets admins into everything for staff', () => {
    signInAs('Admin');
    expect(run(staffGuard)).toBe(true);
    expect(run(adminGuard)).toBe(true);
  });

  it('keeps customers on their own ticket list', () => {
    signInAs('Customer');
    expect(run(customerGuard)).toBe(true);
    expect(run(staffGuard)).toBe('/my-tickets');
    expect(run(signedOutGuard)).toBe('/my-tickets');
  });
});
