import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { provideRouter, Router } from '@angular/router';

import { authInterceptor } from './auth.interceptor';
import { AuthService } from './auth.service';

describe('AuthService + authInterceptor', () => {
  let http: HttpClient;
  let httpMock: HttpTestingController;
  let auth: AuthService;

  const future = new Date(Date.now() + 60 * 60 * 1000).toISOString();

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        provideHttpClient(withInterceptors([authInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    httpMock = TestBed.inject(HttpTestingController);
    auth = TestBed.inject(AuthService);
  });

  afterEach(() => httpMock.verify());

  it('stores the session after login', () => {
    auth.login('max@example.com', 'Password123!').subscribe();
    httpMock.expectOne('/api/auth/login').flush({ token: 'abc', expiresAtUtc: future, displayName: 'Max', onboarded: true });

    expect(auth.isLoggedIn()).toBe(true);
    expect(auth.displayName()).toBe('Max');
    expect(auth.token()).toBe('abc');
  });

  it('adds the bearer token to API calls', () => {
    auth.login('max@example.com', 'Password123!').subscribe();
    httpMock.expectOne('/api/auth/login').flush({ token: 'abc', expiresAtUtc: future, displayName: 'Max', onboarded: true });

    http.get('/api/me').subscribe();
    const request = httpMock.expectOne('/api/me');

    expect(request.request.headers.get('Authorization')).toBe('Bearer abc');
    request.flush({});
  });

  it('treats an expired token as logged out', () => {
    localStorage.setItem('next-level.session', JSON.stringify({ token: 'old', expiresAtUtc: '2000-01-01T00:00:00Z', displayName: 'Max', onboarded: true }));
    const fresh = TestBed.runInInjectionContext(() => new AuthService());

    expect(fresh.isLoggedIn()).toBe(false);
    expect(fresh.token()).toBeNull();
  });

  it('logs out and goes to sign-in on a 401', () => {
    const router = TestBed.inject(Router);
    const navigate = vi.spyOn(router, 'navigate').mockResolvedValue(true);
    auth.login('max@example.com', 'Password123!').subscribe();
    httpMock.expectOne('/api/auth/login').flush({ token: 'abc', expiresAtUtc: future, displayName: 'Max', onboarded: true });

    http.get('/api/me').subscribe({ error: () => undefined });
    httpMock.expectOne('/api/me').flush(null, { status: 401, statusText: 'Unauthorized' });

    expect(auth.isLoggedIn()).toBe(false);
    expect(navigate).toHaveBeenCalledWith(['/login']);
  });
});
