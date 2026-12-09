import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { buildApiUrl } from './api-client';
import type {
  CheckInResponse,
  CommunityMessage,
  MemberAttendanceStats,
  MemberOverview,
  MemberPlansData,
  MemberQuery,
  ProgressLog,
} from '../models/gym.models';

@Injectable({ providedIn: 'root' })
export class MemberPortalApiService {
  private readonly http = inject(HttpClient);

  getOverview() {
    return firstValueFrom(this.http.get<MemberOverview>(buildApiUrl('/member/overview')));
  }

  checkIn() {
    return firstValueFrom(this.http.post<CheckInResponse>(buildApiUrl('/member/check-in'), {}));
  }

  checkOut() {
    return firstValueFrom(
      this.http.post<{ checkedOut: boolean }>(buildApiUrl('/member/check-out'), {})
    );
  }

  getAttendance() {
    return firstValueFrom(
      this.http.get<MemberAttendanceStats>(buildApiUrl('/member/attendance'))
    );
  }

  getPlans() {
    return firstValueFrom(this.http.get<MemberPlansData>(buildApiUrl('/member/plans')));
  }

  toggleWorkoutItem(itemId: number) {
    return firstValueFrom(
      this.http.post<{ completed: boolean }>(
        buildApiUrl(`/member/workout-items/${itemId}/toggle`),
        {}
      )
    );
  }

  toggleMealItem(itemId: number) {
    return firstValueFrom(
      this.http.post<{ completed: boolean }>(
        buildApiUrl(`/member/meal-items/${itemId}/toggle`),
        {}
      )
    );
  }

  updateWeeklyGoal(payload: {
    weekly_workout_target?: number;
    weekly_goal_note?: string;
    current_weight_kg?: number | null;
    target_weight_kg?: number | null;
  }) {
    return firstValueFrom(
      this.http.put<{ weeklyGoal: MemberOverview['weeklyGoal'] }>(
        buildApiUrl('/member/weekly-goal'),
        payload
      )
    );
  }

  getProgress() {
    return firstValueFrom(
      this.http.get<{ logs: ProgressLog[] }>(buildApiUrl('/member/progress'))
    );
  }

  logProgress(payload: {
    weight_kg?: number | null;
    water_liters?: number | null;
    notes?: string;
  }) {
    return firstValueFrom(
      this.http.post<{ log: ProgressLog }>(buildApiUrl('/member/progress'), payload)
    );
  }

  updatePin(currentPin: string, newPin: string) {
    return firstValueFrom(
      this.http.post<{ updated: boolean }>(buildApiUrl('/member/pin'), { currentPin, newPin })
    );
  }

  getCommunityMessages() {
    return firstValueFrom(
      this.http.get<{ messages: CommunityMessage[] }>(buildApiUrl('/member/community'))
    );
  }

  postCommunityMessage(payload: { category: CommunityMessage['category']; message: string }) {
    return firstValueFrom(
      this.http.post<{ message: CommunityMessage }>(buildApiUrl('/member/community'), payload)
    );
  }

  toggleCommunityLike(id: number) {
    return firstValueFrom(
      this.http.post<{ liked: boolean }>(buildApiUrl(`/member/community/${id}/like`), {})
    );
  }

  getQueries() {
    return firstValueFrom(
      this.http.get<{ queries: MemberQuery[] }>(buildApiUrl('/member/queries'))
    );
  }

  createQuery(payload: {
    subject: string;
    category: MemberQuery['category'];
    message: string;
  }) {
    return firstValueFrom(
      this.http.post<{ query: MemberQuery }>(buildApiUrl('/member/queries'), payload)
    );
  }
}
