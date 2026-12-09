import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { firstValueFrom } from 'rxjs';
import { buildApiUrl } from './api-client';
import type {
  Announcement,
  AttendanceRecord,
  CheckInResponse,
  CommunityMessage,
  DashboardData,
  GymSettings,
  Member,
  MemberQuery,
  MotivationTemplate,
  Plan,
  RenewalCandidate,
  UpdateMemberPayload,
  WhatsAppLog,
} from '../models/gym.models';

@Injectable({ providedIn: 'root' })
export class AdminApiService {
  private readonly http = inject(HttpClient);

  getDashboard(date?: string) {
    const suffix = date ? `?date=${encodeURIComponent(date)}` : '';
    return firstValueFrom(this.http.get<DashboardData>(buildApiUrl(`/dashboard${suffix}`)));
  }

  getPlans() {
    return firstValueFrom(this.http.get<{ plans: Plan[] }>(buildApiUrl('/plans')));
  }

  createPlan(payload: { name: string; duration_days: number; price: number; description?: string }) {
    return firstValueFrom(this.http.post<{ plan: Plan }>(buildApiUrl('/plans'), payload));
  }

  updatePlan(id: number, payload: Omit<Partial<Plan>, 'is_active'> & { is_active?: boolean }) {
    return firstValueFrom(this.http.put<{ plan: Plan }>(buildApiUrl(`/plans/${id}`), payload));
  }

  getMembers(params?: { search?: string; status?: string }) {
    const qs = new URLSearchParams();
    if (params?.search) qs.set('search', params.search);
    if (params?.status) qs.set('status', params.status);
    const suffix = qs.toString() ? `?${qs.toString()}` : '';
    return firstValueFrom(this.http.get<{ members: Member[] }>(buildApiUrl(`/members${suffix}`)));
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
      }>(buildApiUrl(`/members/${id}`))
    );
  }

  createMember(payload: {
    full_name: string;
    phone: string;
    email?: string;
    gender?: string;
    goal?: string;
    plan_id: number;
    subscription_start?: string;
    subscription_end?: string;
    payment_method?: string;
    amount_paid?: number;
    whatsapp_opt_in?: boolean;
    notes?: string;
    send_welcome_whatsapp?: boolean;
  }) {
    return firstValueFrom(this.http.post<{ member: Member }>(buildApiUrl('/members'), payload));
  }

  updateMember(id: number, payload: UpdateMemberPayload) {
    return firstValueFrom(
      this.http.put<{ member: Member }>(buildApiUrl(`/members/${id}`), payload)
    );
  }

  renewMember(
    id: number,
    payload: {
      plan_id?: number;
      payment_method?: string;
      amount?: number;
      notes?: string;
      send_confirmation_whatsapp?: boolean;
    }
  ) {
    return firstValueFrom(
      this.http.post<{ member: Member; newStart: string; newEnd: string; amount: number }>(
        buildApiUrl(`/members/${id}/renew`),
        payload
      )
    );
  }

  deleteMember(id: number) {
    return firstValueFrom(this.http.delete<{ deleted: boolean }>(buildApiUrl(`/members/${id}`)));
  }

  getAttendance(date?: string) {
    return firstValueFrom(
      this.http.get<{ date: string; records: AttendanceRecord[]; members: Member[] }>(
        date
          ? buildApiUrl(`/attendance?date=${encodeURIComponent(date)}`)
          : buildApiUrl('/attendance')
      )
    );
  }

  checkIn(
    memberId: number,
    source: 'mobile' | 'kiosk' | 'qr' | 'dashboard' = 'mobile',
    dateStr?: string
  ) {
    return firstValueFrom(
      this.http.post<CheckInResponse>(buildApiUrl('/attendance/check-in'), {
        memberId,
        source,
        dateStr,
      })
    );
  }

  checkOut(memberId: number, dateStr?: string) {
    return firstValueFrom(
      this.http.post<{ checkedOut: boolean }>(buildApiUrl('/attendance/check-out'), {
        memberId,
        dateStr,
      })
    );
  }

  getMotivationTemplates() {
    return firstValueFrom(
      this.http.get<{ templates: MotivationTemplate[] }>(buildApiUrl('/motivation'))
    );
  }

  createMotivationTemplate(payload: {
    title: string;
    category: MotivationTemplate['category'];
    message_template: string;
  }) {
    return firstValueFrom(
      this.http.post<{ template: MotivationTemplate }>(buildApiUrl('/motivation'), payload)
    );
  }

  updateMotivationTemplate(id: number, payload: Record<string, unknown>) {
    return firstValueFrom(
      this.http.put<{ template: MotivationTemplate }>(buildApiUrl(`/motivation/${id}`), payload)
    );
  }

  deleteMotivationTemplate(id: number) {
    return firstValueFrom(
      this.http.delete<{ deleted: boolean }>(buildApiUrl(`/motivation/${id}`))
    );
  }

  sendDailyGreetingsNow(force = false) {
    return firstValueFrom(
      this.http.post<{
        summary: { totalEligible: number; sent: number; skippedDuplicate: number; failed: number };
      }>(buildApiUrl('/automation/send-greetings'), { force })
    );
  }

  getRenewalAlerts(date?: string) {
    const suffix = date ? `?date=${encodeURIComponent(date)}` : '';
    return firstValueFrom(
      this.http.get<{ candidates: RenewalCandidate[] }>(
        buildApiUrl(`/automation/renewal-alerts${suffix}`)
      )
    );
  }

  sendRenewalAlerts(payload?: { memberId?: number; force?: boolean }) {
    return firstValueFrom(
      this.http.post<{
        summary?: { totalEligible: number; sent: number; skippedDuplicate: number; failed: number };
        result?: { sent: boolean; skippedDuplicate: boolean; status: string };
      }>(buildApiUrl('/automation/send-renewal-alerts'), payload ?? {})
    );
  }

  getAnnouncements() {
    return firstValueFrom(
      this.http.get<{ announcements: Announcement[] }>(buildApiUrl('/announcements'))
    );
  }

  createAnnouncement(payload: {
    title: string;
    message: string;
    audience: Announcement['audience'];
    channel: Announcement['channel'];
    mode: 'now' | 'schedule' | 'draft';
    scheduled_at?: string | null;
  }) {
    return firstValueFrom(
      this.http.post<{ announcement: Announcement }>(buildApiUrl('/announcements'), payload)
    );
  }

  sendAnnouncementNow(id: number) {
    return firstValueFrom(
      this.http.post<{ announcement: Announcement }>(buildApiUrl(`/announcements/${id}/send`), {})
    );
  }

  deleteAnnouncement(id: number) {
    return firstValueFrom(
      this.http.delete<{ deleted: boolean }>(buildApiUrl(`/announcements/${id}`))
    );
  }

  getWhatsAppLogs(type = 'all', limit = 100) {
    const qs = new URLSearchParams({ type, limit: String(limit) });
    return firstValueFrom(
      this.http.get<{ logs: WhatsAppLog[] }>(buildApiUrl(`/whatsapp/logs?${qs.toString()}`))
    );
  }

  sendCustomWhatsApp(memberId: number, message: string) {
    return firstValueFrom(
      this.http.post<{ result: { sent: boolean; status: string } }>(
        buildApiUrl('/whatsapp/send-custom'),
        {
          memberId,
          message,
        }
      )
    );
  }

  getSettings() {
    return firstValueFrom(this.http.get<{ settings: GymSettings }>(buildApiUrl('/settings')));
  }

  updateSettings(payload: Partial<GymSettings>) {
    return firstValueFrom(
      this.http.put<{ settings: GymSettings }>(buildApiUrl('/settings'), payload)
    );
  }

  getAdminQueries() {
    return firstValueFrom(
      this.http.get<{ queries: MemberQuery[] }>(buildApiUrl('/admin/queries'))
    );
  }

  replyAdminQuery(
    id: number,
    payload: { reply: string; status: 'replied' | 'resolved'; notify_whatsapp?: boolean }
  ) {
    return firstValueFrom(
      this.http.post<{ query: MemberQuery }>(buildApiUrl(`/admin/queries/${id}/reply`), payload)
    );
  }

  getAdminCommunity() {
    return firstValueFrom(
      this.http.get<{ messages: CommunityMessage[] }>(buildApiUrl('/admin/community'))
    );
  }

  postAdminCommunity(payload: { category?: string; message: string }) {
    return firstValueFrom(
      this.http.post<{ message: CommunityMessage }>(buildApiUrl('/admin/community'), payload)
    );
  }

  deleteAdminCommunity(id: number) {
    return firstValueFrom(
      this.http.delete<{ deleted: boolean }>(buildApiUrl(`/admin/community/${id}`))
    );
  }
}
