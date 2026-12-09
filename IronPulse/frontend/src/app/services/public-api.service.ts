import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { buildApiUrl } from './api-client';
import type { CheckInResponse, HealthStatus, Plan } from '../models/gym.models';

@Injectable({ providedIn: 'root' })
export class PublicApiService {
  private readonly http = inject(HttpClient);

  getHealth() {
    return firstValueFrom(this.http.get<HealthStatus>(buildApiUrl('/health')));
  }

  getPublicPlans() {
    return firstValueFrom(
      this.http.get<{
        plans: Array<Pick<Plan, 'id' | 'name' | 'duration_days' | 'price' | 'description'>>;
      }>(buildApiUrl('/public/plans'))
    );
  }

  kioskCheckIn(memberCode: string) {
    return firstValueFrom(
      this.http.post<CheckInResponse>(buildApiUrl('/kiosk/check-in'), { memberCode })
    );
  }
}
