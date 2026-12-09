import { Injectable, computed, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { getStoredToken, setStoredToken } from './api-client';
import { AuthApiService } from './auth-api.service';
import type { AuthUser } from '../models/gym.models';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly authApi = inject(AuthApiService);
  private readonly router = inject(Router);

  readonly user = signal<AuthUser | null>(null);
  readonly checkingAuth = signal(true);
  readonly authError = signal<string | null>(null);
  readonly isMember = computed(() => this.user()?.role === 'member');

  private initPromise?: Promise<void>;

  init(): Promise<void> {
    if (this.initPromise) {
      return this.initPromise;
    }

    this.initPromise = this.resolveInitialSession();
    return this.initPromise;
  }

  private async resolveInitialSession(): Promise<void> {
    const hash = window.location.hash;
    if (hash.startsWith('#oauth_token=')) {
      const oauthToken = decodeURIComponent(hash.slice('#oauth_token='.length));
      setStoredToken(oauthToken);
      window.history.replaceState(null, '', window.location.pathname + window.location.search);
    } else if (hash.startsWith('#oauth_error=')) {
      this.authError.set(decodeURIComponent(hash.slice('#oauth_error='.length)));
      window.history.replaceState(null, '', window.location.pathname + window.location.search);
    }

    const token = getStoredToken();
    if (!token) {
      this.checkingAuth.set(false);
      return;
    }

    try {
      const res = await this.authApi.me();
      this.user.set(res.user);
    } catch {
      setStoredToken(null);
      this.user.set(null);
    } finally {
      this.checkingAuth.set(false);
    }
  }

  setAuthenticatedUser(user: AuthUser) {
    this.authError.set(null);
    this.user.set(user);
    this.checkingAuth.set(false);
  }

  defaultRouteForUser(user = this.user()): string {
    if (!user) return '/login';
    return user.role === 'member' ? '/member/home' : '/staff/dashboard';
  }

  logout() {
    setStoredToken(null);
    this.user.set(null);
    void this.router.navigate(['/login']);
  }
}
