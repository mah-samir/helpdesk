import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { fakeLanguage, session } from '../../../testing/fakes';
import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('authInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;
  let auth: AuthService;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([{ path: '**', children: [] }]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
        fakeLanguage('ar'),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => backend.verify());

  function signIn() {
    auth.login('sara@acme.test', 'Secret123').subscribe();
    backend.expectOne('/api/auth/login').flush(session('Agent', 'old-token'));
  }

  it('sends the access token, the language and cookies to the API', () => {
    signIn();
    http.get('/api/tickets').subscribe();

    const req = backend.expectOne('/api/tickets');
    expect(req.request.headers.get('Authorization')).toBe('Bearer old-token');
    expect(req.request.headers.get('Accept-Language')).toBe('ar');
    expect(req.request.withCredentials).toBe(true);
    req.flush([]);
  });

  it('leaves calls outside the API alone', () => {
    signIn();
    http.get('/i18n/en.json').subscribe();

    const req = backend.expectOne('/i18n/en.json');
    expect(req.request.headers.has('Authorization')).toBe(false);
    req.flush({});
  });

  it('refreshes once on 401 and retries with the new token', () => {
    signIn();
    let result: unknown;
    http.get('/api/tickets').subscribe((r) => (result = r));

    backend.expectOne('/api/tickets').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/auth/refresh').flush(session('Agent', 'new-token'));

    const retry = backend.expectOne('/api/tickets');
    expect(retry.request.headers.get('Authorization')).toBe('Bearer new-token');
    retry.flush(['ok']);
    expect(result).toEqual(['ok']);
  });

  it('shares one refresh between calls that fail together', () => {
    signIn();
    http.get('/api/tickets').subscribe();
    http.get('/api/dashboard').subscribe();

    backend.expectOne('/api/tickets').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/dashboard').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/auth/refresh').flush(session('Agent', 'new-token'));

    backend.expectOne('/api/tickets').flush([]);
    backend.expectOne('/api/dashboard').flush({});
  });

  it('signs out locally when the refresh is refused', () => {
    signIn();
    const signOut = vi.spyOn(auth, 'signOutLocally');
    let status = 0;
    http.get('/api/tickets').subscribe({ error: (e) => (status = e.status) });

    backend.expectOne('/api/tickets').flush(null, { status: 401, statusText: 'Unauthorized' });
    backend.expectOne('/api/auth/refresh').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(signOut).toHaveBeenCalled();
    expect(status).toBe(401);
    expect(auth.isSignedIn()).toBe(false);
  });

  it('does not try to refresh when signing in fails', () => {
    let status = 0;
    auth.login('sara@acme.test', 'wrong').subscribe({ error: (e) => (status = e.status) });
    backend.expectOne('/api/auth/login').flush(null, { status: 401, statusText: 'Unauthorized' });

    backend.expectNone('/api/auth/refresh');
    expect(status).toBe(401);
  });
});
