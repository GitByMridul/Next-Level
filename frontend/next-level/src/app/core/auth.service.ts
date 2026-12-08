import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, map, tap } from 'rxjs';

import { AuthResponse } from './models';

const STORAGE_KEY = 'next-level.session';

/** Holds the JWT. The token is the only client-side state that matters: all game data lives on the server. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<AuthResponse | null>(readSession());

  readonly isLoggedIn = computed(() => {
    const session = this.session();
    return session !== null && Date.parse(session.expiresAtUtc) > Date.now();
  });
  readonly displayName = computed(() => this.session()?.displayName ?? '');

  token(): string | null {
    return this.isLoggedIn() ? this.session()!.token : null;
  }

  login(email: string, password: string): Observable<void> {
    return this.http.post<AuthResponse>('/api/auth/login', { email, password }).pipe(
      tap((response) => this.store(response)),
      map(() => undefined),
    );
  }

  register(input: { email: string; password: string; displayName: string; timeZoneId: string }): Observable<void> {
    return this.http.post<AuthResponse>('/api/auth/register', input).pipe(
      tap((response) => this.store(response)),
      map(() => undefined),
    );
  }

  logout(): void {
    localStorage.removeItem(STORAGE_KEY);
    this.session.set(null);
  }

  private store(response: AuthResponse): void {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(response));
    this.session.set(response);
  }
}

function readSession(): AuthResponse | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as AuthResponse) : null;
  } catch {
    return null;
  }
}
