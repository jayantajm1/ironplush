import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { buildApiUrl } from './api-client';
import type { AuthUser, OAuthProvidersStatus } from '../models/gym.models';

@Injectable({ providedIn: 'root' })
export class AuthApiService {
  private readonly http = inject(HttpClient);

  login(email: string, password: string) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>(buildApiUrl('/auth/login'), {
        email,
        password,
      })
    );
  }

  memberLogin(identifier: string, pin: string) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>(buildApiUrl('/auth/member-login'), {
        identifier,
        pin,
      })
    );
  }

  registerMember(payload: {
    full_name: string;
    phone: string;
    email?: string;
    pin: string;
    goal?: string;
    plan_id?: number;
    whatsapp_opt_in?: boolean;
  }) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>(buildApiUrl('/auth/register'), {
        accountType: 'member',
        ...payload,
      })
    );
  }

  registerStaff(payload: { name: string; email: string; password: string }) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>(buildApiUrl('/auth/register'), {
        accountType: 'staff',
        ...payload,
      })
    );
  }

  getOAuthProviders() {
    return firstValueFrom(
      this.http.get<OAuthProvidersStatus>(buildApiUrl('/auth/oauth/providers'))
    );
  }

  oauthSandboxLogin(payload: {
    provider: 'google' | 'github';
    role: 'member' | 'staff';
    email: string;
    name: string;
  }) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>(
        buildApiUrl('/auth/oauth/sandbox'),
        payload
      )
    );
  }

  getOAuthLoginUrl(
    provider: 'google' | 'github',
    role: 'member' | 'staff',
    origin: string
  ): string {
    const params = new URLSearchParams({ role, origin });
    return `${buildApiUrl(`/auth/oauth/${provider}`)}?${params.toString()}`;
  }

  me() {
    return firstValueFrom(this.http.get<{ user: AuthUser }>(buildApiUrl('/auth/me')));
  }
}
