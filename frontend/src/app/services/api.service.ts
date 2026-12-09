import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { catchError, firstValueFrom, throwError } from 'rxjs';
import type {
  AdminAllUsersHistory,
  AdminMemberFullHistory,
  Announcement,
  AttendanceRecord,
  AuthUser,
  CheckInResponse,
  CommunityMessage,
  DashboardData,
  DietLog,
  GymSettings,
  Member,
  MemberAttendanceStats,
  MemberDietHistory,
  MemberOverview,
  MemberPlansData,
  MemberQuery,
  MemberWorkoutHistory,
  MotivationTemplate,
  OAuthProvidersStatus,
  Plan,
  ProgressLog,
  RenewalCandidate,
  WhatsAppLog,
  WorkoutLog,
} from '../models/gym.models';

const TOKEN_KEY = 'ironpulse_token';

export function getStoredToken(): string | null {
  return localStorage.getItem(TOKEN_KEY);
}

export function setStoredToken(token: string | null): void {
  if (token) {
    localStorage.setItem(TOKEN_KEY, token);
  } else {
    localStorage.removeItem(TOKEN_KEY);
  }
}

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const token = getStoredToken();
  const cloned = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(cloned).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401) {
        setStoredToken(null);
      }
      const message =
        (err.error && typeof err.error === 'object' && 'error' in err.error
          ? String(err.error.error)
          : null) || `Request failed (${err.status})`;
      return throwError(() => new Error(message));
    })
  );
};

@Injectable({ providedIn: 'root' })
export class ApiService {
  private readonly http = inject(HttpClient);

  login(email: string, password: string) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>('/api/auth/login', { email, password })
    );
  }

  memberLogin(identifier: string, pin: string) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>('/api/auth/member-login', {
        identifier,
        pin,
      })
    );
  }

  getPublicPlans() {
    return firstValueFrom(
      this.http.get<{ plans: Array<Pick<Plan, 'id' | 'name' | 'duration_days' | 'price' | 'description'>> }>(
        '/api/public/plans'
      )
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
      this.http.post<{ token: string; user: AuthUser }>('/api/auth/register', {
        accountType: 'member',
        ...payload,
      })
    );
  }

  registerStaff(payload: { name: string; email: string; password: string }) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>('/api/auth/register', {
        accountType: 'staff',
        ...payload,
      })
    );
  }

  getOAuthProviders() {
    return firstValueFrom(this.http.get<OAuthProvidersStatus>('/api/auth/oauth/providers'));
  }

  oauthSandboxLogin(payload: {
    provider: 'google' | 'github';
    role: 'member' | 'staff';
    email: string;
    name: string;
  }) {
    return firstValueFrom(
      this.http.post<{ token: string; user: AuthUser }>('/api/auth/oauth/sandbox', payload)
    );
  }

  me() {
    return firstValueFrom(this.http.get<{ user: AuthUser }>('/api/auth/me'));
  }

  kioskCheckIn(memberCode: string) {
    return firstValueFrom(
      this.http.post<CheckInResponse>('/api/kiosk/check-in', { memberCode })
    );
  }

  // Staff / Admin
  getDashboard() {
    return firstValueFrom(this.http.get<DashboardData>('/api/dashboard'));
  }

  getPlans() {
    return firstValueFrom(this.http.get<{ plans: Plan[] }>('/api/plans'));
  }

  createPlan(payload: { name: string; duration_days: number; price: number; description?: string }) {
    return firstValueFrom(this.http.post<{ plan: Plan }>('/api/plans', payload));
  }

  updatePlan(id: number, payload: Omit<Partial<Plan>, 'is_active'> & { is_active?: boolean }) {
    return firstValueFrom(this.http.put<{ plan: Plan }>(`/api/plans/${id}`, payload));
  }

  getMembers(params?: { search?: string; status?: string }) {
    const qs = new URLSearchParams();
    if (params?.search) qs.set('search', params.search);
    if (params?.status) qs.set('status', params.status);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return firstValueFrom(this.http.get<{ members: Member[] }>(`/api/members${suffix}`));
  }

  getMemberDetail(id: number) {
    return firstValueFrom(
      this.http.get<{
        member: Member;
        attendanceHistory: AttendanceRecord[];
        payments: Array<{
          id: number;
          amount: number;
          payment_method: string;
          period_start: string;
          period_end: string;
          paid_at: string;
          plan_name: string | null;
          notes: string;
        }>;
        whatsappLogs: WhatsAppLog[];
      }>(`/api/members/${id}`)
    );
  }

  createMember(payload: {
    full_name: string;
    phone: string;
    email?: string;
    goal?: string;
    plan_id: number;
    payment_method?: string;
    whatsapp_opt_in?: boolean;
    send_welcome_whatsapp?: boolean;
  }) {
    return firstValueFrom(this.http.post<{ member: Member }>('/api/members', payload));
  }

  renewMember(id: number, payload: { plan_id?: number; payment_method?: string; amount?: number; notes?: string }) {
    return firstValueFrom(
      this.http.post<{ member: Member; newStart: string; newEnd: string; amount: number }>(
        `/api/members/${id}/renew`,
        payload
      )
    );
  }

  deleteMember(id: number) {
    return firstValueFrom(this.http.delete<{ deleted: boolean }>(`/api/members/${id}`));
  }

  getAttendance(date?: string) {
    return firstValueFrom(
      this.http.get<{ date: string; records: AttendanceRecord[]; members: Member[] }>(
        date ? `/api/attendance?date=${encodeURIComponent(date)}` : '/api/attendance'
      )
    );
  }

  checkIn(memberId: number, source: 'mobile' | 'kiosk' | 'qr' | 'dashboard' = 'mobile') {
    return firstValueFrom(
      this.http.post<CheckInResponse>('/api/attendance/check-in', { memberId, source })
    );
  }

  checkOut(memberId: number) {
    return firstValueFrom(
      this.http.post<{ checkedOut: boolean }>('/api/attendance/check-out', { memberId })
    );
  }

  getMotivationTemplates() {
    return firstValueFrom(this.http.get<{ templates: MotivationTemplate[] }>('/api/motivation'));
  }

  createMotivationTemplate(payload: {
    title: string;
    category: MotivationTemplate['category'];
    message_template: string;
  }) {
    return firstValueFrom(this.http.post<{ template: MotivationTemplate }>('/api/motivation', payload));
  }

  updateMotivationTemplate(id: number, payload: Record<string, unknown>) {
    return firstValueFrom(
      this.http.put<{ template: MotivationTemplate }>(`/api/motivation/${id}`, payload)
    );
  }

  deleteMotivationTemplate(id: number) {
    return firstValueFrom(this.http.delete<{ deleted: boolean }>(`/api/motivation/${id}`));
  }

  sendDailyGreetingsNow(force = false) {
    return firstValueFrom(
      this.http.post<{ summary: { totalEligible: number; sent: number; skippedDuplicate: number; failed: number } }>(
        '/api/automation/send-greetings',
        { force }
      )
    );
  }

  getRenewalAlerts() {
    return firstValueFrom(
      this.http.get<{ candidates: RenewalCandidate[] }>('/api/automation/renewal-alerts')
    );
  }

  sendRenewalAlerts(payload?: { memberId?: number; force?: boolean }) {
    return firstValueFrom(
      this.http.post<{
        summary?: { totalEligible: number; sent: number; skippedDuplicate: number; failed: number };
        result?: { sent: boolean; skippedDuplicate: boolean; status: string };
      }>('/api/automation/send-renewal-alerts', payload ?? {})
    );
  }

  getAnnouncements() {
    return firstValueFrom(this.http.get<{ announcements: Announcement[] }>('/api/announcements'));
  }

  createAnnouncement(payload: {
    title: string;
    message: string;
    audience: Announcement['audience'];
    channel: Announcement['channel'];
    mode: 'now' | 'schedule' | 'draft';
    scheduled_at?: string | null;
  }) {
    return firstValueFrom(this.http.post<{ announcement: Announcement }>('/api/announcements', payload));
  }

  sendAnnouncementNow(id: number) {
    return firstValueFrom(
      this.http.post<{ announcement: Announcement }>(`/api/announcements/${id}/send`, {})
    );
  }

  deleteAnnouncement(id: number) {
    return firstValueFrom(this.http.delete<{ deleted: boolean }>(`/api/announcements/${id}`));
  }

  getWhatsAppLogs(type = 'all') {
    return firstValueFrom(
      this.http.get<{ logs: WhatsAppLog[] }>(`/api/whatsapp/logs?type=${encodeURIComponent(type)}`)
    );
  }

  sendCustomWhatsApp(memberId: number, message: string) {
    return firstValueFrom(
      this.http.post<{ result: { sent: boolean; status: string } }>('/api/whatsapp/send-custom', {
        memberId,
        message,
      })
    );
  }

  getSettings() {
    return firstValueFrom(this.http.get<{ settings: GymSettings }>('/api/settings'));
  }

  updateSettings(payload: Partial<GymSettings>) {
    return firstValueFrom(this.http.put<{ settings: GymSettings }>('/api/settings', payload));
  }

  getAdminQueries() {
    return firstValueFrom(this.http.get<{ queries: MemberQuery[] }>('/api/admin/queries'));
  }

  replyAdminQuery(
    id: number,
    payload: { reply: string; status: 'replied' | 'resolved'; notify_whatsapp?: boolean }
  ) {
    return firstValueFrom(
      this.http.post<{ query: MemberQuery }>(`/api/admin/queries/${id}/reply`, payload)
    );
  }

  getAdminAllUsersHistory(params?: {
    memberId?: number | null;
    type?: 'all' | 'workout' | 'diet' | 'attendance';
    days?: number;
    search?: string;
    from?: string;
    to?: string;
  }) {
    const qs = new URLSearchParams();
    if (params?.memberId) qs.set('memberId', String(params.memberId));
    if (params?.type) qs.set('type', params.type);
    if (params?.days) qs.set('days', String(params.days));
    if (params?.search) qs.set('search', params.search);
    if (params?.from) qs.set('from', params.from);
    if (params?.to) qs.set('to', params.to);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return firstValueFrom(this.http.get<AdminAllUsersHistory>(`/api/admin/history${suffix}`));
  }

  getAdminMemberHistory(memberId: number, days = 30) {
    return firstValueFrom(
      this.http.get<AdminMemberFullHistory>(`/api/admin/members/${memberId}/history?days=${days}`)
    );
  }

  // Member Portal
  getMemberOverview() {
    return firstValueFrom(this.http.get<MemberOverview>('/api/member/overview'));
  }

  memberCheckIn() {
    return firstValueFrom(this.http.post<CheckInResponse>('/api/member/check-in', {}));
  }

  memberCheckOut() {
    return firstValueFrom(this.http.post<{ checkedOut: boolean }>('/api/member/check-out', {}));
  }

  getMemberAttendance() {
    return firstValueFrom(this.http.get<MemberAttendanceStats>('/api/member/attendance'));
  }

  getMemberPlans(date?: string) {
    const suffix = date ? `?date=${encodeURIComponent(date)}` : '';
    return firstValueFrom(this.http.get<MemberPlansData>(`/api/member/plans${suffix}`));
  }

  toggleWorkoutItem(itemId: number, date?: string) {
    const suffix = date ? `?date=${encodeURIComponent(date)}` : '';
    return firstValueFrom(
      this.http.post<{ completed: boolean }>(`/api/member/workout-items/${itemId}/toggle${suffix}`, {})
    );
  }

  toggleMealItem(itemId: number, date?: string) {
    const suffix = date ? `?date=${encodeURIComponent(date)}` : '';
    return firstValueFrom(
      this.http.post<{ completed: boolean }>(`/api/member/meal-items/${itemId}/toggle${suffix}`, {})
    );
  }

  getMemberWorkoutHistory(days = 30) {
    return firstValueFrom(
      this.http.get<MemberWorkoutHistory>(`/api/member/workout-history?days=${days}`)
    );
  }

  logMemberWorkout(payload: {
    log_date?: string;
    exercise_name: string;
    category?: string;
    sets_reps?: string;
    weight_kg?: number | null;
    duration_minutes?: number | null;
    calories_burned?: number | null;
    notes?: string;
  }) {
    return firstValueFrom(this.http.post<{ log: WorkoutLog }>('/api/member/workout-logs', payload));
  }

  deleteMemberWorkoutLog(id: number) {
    return firstValueFrom(this.http.delete<{ deleted: boolean }>(`/api/member/workout-logs/${id}`));
  }

  getMemberDietHistory(days = 30) {
    return firstValueFrom(
      this.http.get<MemberDietHistory>(`/api/member/diet-history?days=${days}`)
    );
  }

  logMemberDiet(payload: {
    log_date?: string;
    meal_slot?: string;
    food_name: string;
    calories: number;
    protein_g: number;
    carbs_g: number;
    fats_g: number;
    notes?: string;
  }) {
    return firstValueFrom(this.http.post<{ log: DietLog }>('/api/member/diet-logs', payload));
  }

  deleteMemberDietLog(id: number) {
    return firstValueFrom(this.http.delete<{ deleted: boolean }>(`/api/member/diet-logs/${id}`));
  }

  updateWeeklyGoal(payload: {
    weekly_workout_target?: number;
    weekly_goal_note?: string;
    current_weight_kg?: number | null;
    target_weight_kg?: number | null;
  }) {
    return firstValueFrom(
      this.http.put<{ weeklyGoal: MemberOverview['weeklyGoal'] }>('/api/member/weekly-goal', payload)
    );
  }

  getMemberProgress() {
    return firstValueFrom(this.http.get<{ logs: ProgressLog[] }>('/api/member/progress'));
  }

  logMemberProgress(payload: {
    weight_kg?: number | null;
    water_liters?: number | null;
    notes?: string;
  }) {
    return firstValueFrom(this.http.post<{ log: ProgressLog }>('/api/member/progress', payload));
  }

  updateMemberPin(currentPin: string, newPin: string) {
    return firstValueFrom(
      this.http.post<{ updated: boolean }>('/api/member/pin', { currentPin, newPin })
    );
  }

  getCommunityMessages() {
    return firstValueFrom(this.http.get<{ messages: CommunityMessage[] }>('/api/member/community'));
  }

  postCommunityMessage(payload: { category: CommunityMessage['category']; message: string }) {
    return firstValueFrom(
      this.http.post<{ message: CommunityMessage }>('/api/member/community', payload)
    );
  }

  toggleCommunityLike(id: number) {
    return firstValueFrom(
      this.http.post<{ liked: boolean }>(`/api/member/community/${id}/like`, {})
    );
  }

  getMemberQueries() {
    return firstValueFrom(this.http.get<{ queries: MemberQuery[] }>('/api/member/queries'));
  }

  createMemberQuery(payload: {
    subject: string;
    category: MemberQuery['category'];
    message: string;
  }) {
    return firstValueFrom(this.http.post<{ query: MemberQuery }>('/api/member/queries', payload));
  }
}
