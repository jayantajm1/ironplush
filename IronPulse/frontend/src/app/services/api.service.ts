import { Injectable, inject } from '@angular/core';
import { AuthApiService } from './auth-api.service';
import { PublicApiService } from './public-api.service';
import { AdminApiService } from './admin-api.service';
import { MemberPortalApiService } from './member-portal-api.service';
import type {
  Announcement,
  GymSettings,
  MemberQuery,
  MotivationTemplate,
  Plan,
  UpdateMemberPayload,
  CommunityMessage,
} from '../models/gym.models';

export { buildApiUrl, getStoredToken, setStoredToken, authInterceptor } from './api-client';

@Injectable({ providedIn: 'root' })
export class ApiService {
  readonly auth = inject(AuthApiService);
  readonly public = inject(PublicApiService);
  readonly admin = inject(AdminApiService);
  readonly memberPortal = inject(MemberPortalApiService);

  getOAuthLoginUrl(provider: 'google' | 'github', role: 'member' | 'staff', origin: string): string {
    return this.auth.getOAuthLoginUrl(provider, role, origin);
  }

  login(email: string, password: string) {
    return this.auth.login(email, password);
  }

  memberLogin(identifier: string, pin: string) {
    return this.auth.memberLogin(identifier, pin);
  }

  getPublicPlans() {
    return this.public.getPublicPlans();
  }

  getHealth() {
    return this.public.getHealth();
  }

  registerMember(payload: Parameters<AuthApiService['registerMember']>[0]) {
    return this.auth.registerMember(payload);
  }

  registerStaff(payload: { name: string; email: string; password: string }) {
    return this.auth.registerStaff(payload);
  }

  getOAuthProviders() {
    return this.auth.getOAuthProviders();
  }

  oauthSandboxLogin(payload: Parameters<AuthApiService['oauthSandboxLogin']>[0]) {
    return this.auth.oauthSandboxLogin(payload);
  }

  me() {
    return this.auth.me();
  }

  kioskCheckIn(memberCode: string) {
    return this.public.kioskCheckIn(memberCode);
  }

  // Staff / Admin
  getDashboard(date?: string) {
    return this.admin.getDashboard(date);
  }

  getPlans() {
    return this.admin.getPlans();
  }

  createPlan(payload: { name: string; duration_days: number; price: number; description?: string }) {
    return this.admin.createPlan(payload);
  }

  updatePlan(id: number, payload: Omit<Partial<Plan>, 'is_active'> & { is_active?: boolean }) {
    return this.admin.updatePlan(id, payload);
  }

  getMembers(params?: { search?: string; status?: string }) {
    return this.admin.getMembers(params);
  }

  getMemberDetail(id: number) {
    return this.admin.getMemberDetail(id);
  }

  createMember(payload: Parameters<AdminApiService['createMember']>[0]) {
    return this.admin.createMember(payload);
  }

  updateMember(id: number, payload: UpdateMemberPayload) {
    return this.admin.updateMember(id, payload);
  }

  renewMember(id: number, payload: Parameters<AdminApiService['renewMember']>[1]) {
    return this.admin.renewMember(id, payload);
  }

  deleteMember(id: number) {
    return this.admin.deleteMember(id);
  }

  getAttendance(date?: string) {
    return this.admin.getAttendance(date);
  }

  checkIn(memberId: number, source: 'mobile' | 'kiosk' | 'qr' | 'dashboard' = 'mobile', dateStr?: string) {
    return this.admin.checkIn(memberId, source, dateStr);
  }

  checkOut(memberId: number, dateStr?: string) {
    return this.admin.checkOut(memberId, dateStr);
  }

  getMotivationTemplates() {
    return this.admin.getMotivationTemplates();
  }

  createMotivationTemplate(payload: {
    title: string;
    category: MotivationTemplate['category'];
    message_template: string;
  }) {
    return this.admin.createMotivationTemplate(payload);
  }

  updateMotivationTemplate(id: number, payload: Record<string, unknown>) {
    return this.admin.updateMotivationTemplate(id, payload);
  }

  deleteMotivationTemplate(id: number) {
    return this.admin.deleteMotivationTemplate(id);
  }

  sendDailyGreetingsNow(force = false) {
    return this.admin.sendDailyGreetingsNow(force);
  }

  getRenewalAlerts(date?: string) {
    return this.admin.getRenewalAlerts(date);
  }

  sendRenewalAlerts(payload?: { memberId?: number; force?: boolean }) {
    return this.admin.sendRenewalAlerts(payload);
  }

  getAnnouncements() {
    return this.admin.getAnnouncements();
  }

  createAnnouncement(payload: {
    title: string;
    message: string;
    audience: Announcement['audience'];
    channel: Announcement['channel'];
    mode: 'now' | 'schedule' | 'draft';
    scheduled_at?: string | null;
  }) {
    return this.admin.createAnnouncement(payload);
  }

  sendAnnouncementNow(id: number) {
    return this.admin.sendAnnouncementNow(id);
  }

  deleteAnnouncement(id: number) {
    return this.admin.deleteAnnouncement(id);
  }

  getWhatsAppLogs(type = 'all', limit = 100) {
    return this.admin.getWhatsAppLogs(type, limit);
  }

  sendCustomWhatsApp(memberId: number, message: string) {
    return this.admin.sendCustomWhatsApp(memberId, message);
  }

  getSettings() {
    return this.admin.getSettings();
  }

  updateSettings(payload: Partial<GymSettings>) {
    return this.admin.updateSettings(payload);
  }

  getAdminQueries() {
    return this.admin.getAdminQueries();
  }

  replyAdminQuery(
    id: number,
    payload: { reply: string; status: 'replied' | 'resolved'; notify_whatsapp?: boolean }
  ) {
    return this.admin.replyAdminQuery(id, payload);
  }

  getAdminCommunity() {
    return this.admin.getAdminCommunity();
  }

  postAdminCommunity(payload: { category?: string; message: string }) {
    return this.admin.postAdminCommunity(payload);
  }

  deleteAdminCommunity(id: number) {
    return this.admin.deleteAdminCommunity(id);
  }

  // Member Portal
  getMemberOverview() {
    return this.memberPortal.getOverview();
  }

  memberCheckIn() {
    return this.memberPortal.checkIn();
  }

  memberCheckOut() {
    return this.memberPortal.checkOut();
  }

  getMemberAttendance() {
    return this.memberPortal.getAttendance();
  }

  getMemberPlans() {
    return this.memberPortal.getPlans();
  }

  toggleWorkoutItem(itemId: number) {
    return this.memberPortal.toggleWorkoutItem(itemId);
  }

  toggleMealItem(itemId: number) {
    return this.memberPortal.toggleMealItem(itemId);
  }

  updateWeeklyGoal(payload: Parameters<MemberPortalApiService['updateWeeklyGoal']>[0]) {
    return this.memberPortal.updateWeeklyGoal(payload);
  }

  getMemberProgress() {
    return this.memberPortal.getProgress();
  }

  logMemberProgress(payload: Parameters<MemberPortalApiService['logProgress']>[0]) {
    return this.memberPortal.logProgress(payload);
  }

  updateMemberPin(currentPin: string, newPin: string) {
    return this.memberPortal.updatePin(currentPin, newPin);
  }

  getCommunityMessages() {
    return this.memberPortal.getCommunityMessages();
  }

  postCommunityMessage(payload: { category: CommunityMessage['category']; message: string }) {
    return this.memberPortal.postCommunityMessage(payload);
  }

  toggleCommunityLike(id: number) {
    return this.memberPortal.toggleCommunityLike(id);
  }

  getMemberQueries() {
    return this.memberPortal.getQueries();
  }

  createMemberQuery(payload: {
    subject: string;
    category: MemberQuery['category'];
    message: string;
  }) {
    return this.memberPortal.createQuery(payload);
  }
}
