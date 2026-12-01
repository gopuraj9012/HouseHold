import { HttpClient } from '@angular/common/http';
import { Injectable, computed, inject, signal } from '@angular/core';
import { Observable, tap } from 'rxjs';

export type Role = 'Client' | 'Provider' | 'Admin';

export interface UserSummary {
  id: string;
  email: string;
  fullName: string;
  role: Role;
  countryCode: string;
}

export interface AuthResponse {
  accessToken: string;
  expiresAt: string;
  user: UserSummary;
}

export interface RegisterRequest {
  email: string;
  password: string;
  fullName: string;
  phone?: string | null;
  countryCode: string;
  role: 'Client' | 'Provider';
}

const STORAGE_KEY = 'household.auth';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly session = signal<AuthResponse | null>(this.restore());

  readonly user = computed(() => this.session()?.user ?? null);
  readonly isLoggedIn = computed(() => this.user() !== null);

  get token(): string | null {
    return this.session()?.accessToken ?? null;
  }

  register(req: RegisterRequest): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/register', req).pipe(tap((r) => this.save(r)));
  }

  login(email: string, password: string): Observable<AuthResponse> {
    return this.http.post<AuthResponse>('/api/auth/login', { email, password }).pipe(tap((r) => this.save(r)));
  }

  logout(): void {
    this.session.set(null);
    try { localStorage.removeItem(STORAGE_KEY); } catch { /* storage unavailable */ }
  }

  private save(r: AuthResponse): void {
    this.session.set(r);
    try { localStorage.setItem(STORAGE_KEY, JSON.stringify(r)); } catch { /* storage unavailable */ }
  }

  private restore(): AuthResponse | null {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      if (!raw) return null;
      const r = JSON.parse(raw) as AuthResponse;
      return new Date(r.expiresAt) > new Date() ? r : null;
    } catch {
      return null;
    }
  }
}
