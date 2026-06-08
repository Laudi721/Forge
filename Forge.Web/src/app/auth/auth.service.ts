import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

export interface LoginRequest {
  login: string;
  password: string;
}

export interface UserPreferences {
  themePreference?: string | null;
}

export interface LoginResponse {
  success: boolean;
  message?: string;
  userId?: number;
  login?: string;
  name?: string;
  token?: string;
  expiresAtUtc?: string;
  preferences?: UserPreferences;
  claims?: string[];
}

export interface CurrentUser {
  userId: number;
  login: string;
  name?: string;
}

export interface CurrentUserResponse {
  userId: number;
  login: string;
  name?: string;
  claims: string[];
}

export interface RefreshTokenResponse {
  token: string;
  expiresAtUtc?: string;
  claims: string[];
}

interface StoredSession {
  user: CurrentUser;
  token: string;
  expiresAtUtc?: string;
  preferences: UserPreferences;
  claims: string[];
}

const STORAGE_KEY = 'tm.session';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = '/api/auth';

  private readonly _session = signal<StoredSession | null>(this.readFromStorage());

  readonly currentUser = computed<CurrentUser | null>(() => this._session()?.user ?? null);
  readonly isLoggedIn = computed(() => this._session() !== null);
  readonly preferences = computed<UserPreferences | null>(() => this._session()?.preferences ?? null);
  readonly claims = computed<ReadonlySet<string>>(() => new Set(this._session()?.claims ?? []));

  hasClaim(key: string): boolean {
    return this.claims().has(key);
  }

  /** Zwraca true gdy użytkownik ma którykolwiek z podanych claimów — przydatne do gatingu obszaru. */
  hasAnyClaim(keys: readonly string[]): boolean {
    const owned = this.claims();
    return keys.some(k => owned.has(k));
  }

  getToken(): string | null {
    const session = this._session();
    if (!session) {
      return null;
    }
    if (session.expiresAtUtc && new Date(session.expiresAtUtc).getTime() < Date.now()) {
      this.logout();
      return null;
    }
    return session.token;
  }

  login(payload: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${this.apiUrl}/login`, payload).pipe(
      tap(response => {
        if (response.success && response.token && response.userId != null && response.login) {
          const session: StoredSession = {
            user: {
              userId: response.userId,
              login: response.login,
              name: response.name
            },
            token: response.token,
            expiresAtUtc: response.expiresAtUtc,
            preferences: response.preferences ?? {},
            claims: response.claims ?? []
          };
          this._session.set(session);
          localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
        }
      })
    );
  }

  logout(): void {
    this._session.set(null);
    localStorage.removeItem(STORAGE_KEY);
  }

  /**
   * Wymienia JWT na nowy z aktualnymi claims (POST /api/auth/refresh). Wywoływane przy starcie
   * sesji i po realtime'owej zmianie ról/uprawnień — kolejne żądania backendu (chronione politykami)
   * automatycznie używają już nowego tokenu, bez wymuszania relogu.
   */
  refresh(): Observable<RefreshTokenResponse> {
    return this.http.post<RefreshTokenResponse>(`${this.apiUrl}/refresh`, {}).pipe(
      tap(res => {
        const session = this._session();
        if (!session) return;
        const next: StoredSession = {
          ...session,
          token: res.token,
          expiresAtUtc: res.expiresAtUtc,
          claims: res.claims ?? []
        };
        this._session.set(next);
        localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
      })
    );
  }

  /**
   * Updates the in-memory + persisted session with new preferences without re-issuing a token.
   * Used by feature services (e.g. ThemeService) after they successfully save a change.
   */
  updatePreferences(patch: Partial<UserPreferences>): void {
    const session = this._session();
    if (!session) return;
    const next: StoredSession = {
      ...session,
      preferences: { ...session.preferences, ...patch }
    };
    this._session.set(next);
    localStorage.setItem(STORAGE_KEY, JSON.stringify(next));
  }

  private readFromStorage(): StoredSession | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) {
        return null;
      }
      const session = JSON.parse(raw) as StoredSession;
      if (session.expiresAtUtc && new Date(session.expiresAtUtc).getTime() < Date.now()) {
        localStorage.removeItem(STORAGE_KEY);
        return null;
      }
      // Backward compat: pre-preferences sessions don't have the field.
      if (!session.preferences) {
        session.preferences = {};
      }
      if (!session.claims) {
        session.claims = [];
      }
      return session;
    } catch {
      return null;
    }
  }
}
