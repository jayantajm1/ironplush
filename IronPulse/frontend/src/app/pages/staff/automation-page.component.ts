import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  BellRing,
  CalendarClock,
  CheckCircle2,
  HelpCircle,
  Megaphone,
  MessageSquare,
  Plus,
  Send,
  Sparkles,
  Trash2,
  LucideAngularModule,
} from 'lucide-angular';
import { AdminApiService } from '../../services/admin-api.service';
import { ToastService } from '../../services/toast.service';
import type {
  Announcement,
  MemberQuery,
  MotivationTemplate,
  RenewalCandidate,
  WhatsAppLog,
} from '../../models/gym.models';
import { StatusBadgeComponent } from '../../components/status-badge.component';

type SubTab = 'renewals' | 'queries' | 'motivation' | 'announcements' | 'logs';

@Component({
  selector: 'app-automation-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, StatusBadgeComponent],
  template: `
    <div class="space-y-4">
      <div>
        <h1 class="text-xl font-extrabold text-white">WhatsApp &amp; Automation</h1>
        <p class="text-xs text-slate-400">
          4-day renewal reminders, member queries, daily greetings, scheduled broadcasts &amp; outbox logs
        </p>
      </div>

      <div class="flex flex-wrap items-center gap-1.5">
        <button type="button" (click)="subTab.set('renewals')" [class]="tabCls('renewals')">
          <lucide-icon [img]="BellRingIcon" class="w-3.5 h-3.5"></lucide-icon>
          Renewal Alerts ({{ candidates().length }})
        </button>
        <button type="button" (click)="subTab.set('queries')" [class]="tabCls('queries')">
          <lucide-icon [img]="HelpCircleIcon" class="w-3.5 h-3.5"></lucide-icon>
          Member Queries ({{ openQueryCount() }} open)
        </button>
        <button type="button" (click)="subTab.set('motivation')" [class]="tabCls('motivation')">
          <lucide-icon [img]="SparklesIcon" class="w-3.5 h-3.5"></lucide-icon>
          Daily Motivation
        </button>
        <button type="button" (click)="subTab.set('announcements')" [class]="tabCls('announcements')">
          <lucide-icon [img]="MegaphoneIcon" class="w-3.5 h-3.5"></lucide-icon>
          Announcements
        </button>
        <button type="button" (click)="subTab.set('logs')" [class]="tabCls('logs')">
          <lucide-icon [img]="MessageSquareIcon" class="w-3.5 h-3.5"></lucide-icon>
          WhatsApp Logs ({{ logs().length }})
        </button>
      </div>

      @if (loading()) {
        <div class="py-8 text-center text-sm text-slate-400">Loading automation...</div>
      } @else if (subTab() === 'renewals') {
        <div class="space-y-4">
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
            <div>
              <h2 class="text-sm font-bold text-white flex items-center gap-2">
                <lucide-icon [img]="CalendarClockIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
                Members Expiring Soon
              </h2>
              <p class="text-xs text-slate-400">Automatically alerted daily via WhatsApp when within the renewal window</p>
            </div>
            <button
              type="button"
              (click)="blastRenewalAlerts()"
              [disabled]="busy() === 'blast-renewals' || candidates().length === 0"
              class="inline-flex items-center justify-center gap-2 rounded-xl bg-amber-500 hover:bg-amber-400 disabled:opacity-50 text-slate-950 font-bold px-4 py-2.5 text-xs transition cursor-pointer"
            >
              <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
              {{ busy() === 'blast-renewals' ? 'Sending...' : 'Send All Pending Alerts' }}
            </button>
          </div>

          @if (candidates().length === 0) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
              No members are currently in the renewal alert window.
            </div>
          } @else {
            <div class="space-y-3">
              @for (c of candidates(); track c.id) {
                <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <div>
                      <div class="flex items-center gap-2">
                        <span class="font-bold text-sm text-white">{{ c.full_name }}</span>
                        <app-status-badge [status]="c.computed_status" [daysRemaining]="c.days_remaining"></app-status-badge>
                      </div>
                      <p class="text-xs text-slate-400 mt-0.5">{{ c.member_code }} • {{ c.phone }} • Ends {{ c.subscription_end }}</p>
                    </div>
                    <button
                      type="button"
                      (click)="sendSingleRenewalAlert(c.id, c.full_name)"
                      [disabled]="busy() === 'alert-' + c.id"
                      class="inline-flex items-center gap-1.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-3.5 py-2 text-xs transition cursor-pointer"
                    >
                      <lucide-icon [img]="MessageSquareIcon" class="w-3.5 h-3.5"></lucide-icon>
                      {{ c.already_sent_today ? 'Sent Today' : 'Send Alert' }}
                    </button>
                  </div>
                  <p class="text-xs text-slate-300 bg-slate-950 rounded-xl p-3 border border-slate-800">“{{ c.preview_message }}”</p>
                </div>
              }
            </div>
          }
        </div>
      } @else if (subTab() === 'queries') {
        <div class="space-y-3">
          @if (queries().length === 0) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
              No member queries yet.
            </div>
          } @else {
            @for (q of queries(); track q.id) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <div class="flex items-center gap-2">
                      <span class="font-bold text-sm text-white">{{ q.subject }}</span>
                      <span class="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] uppercase text-slate-300">{{ q.category }}</span>
                    </div>
                    <p class="text-xs text-slate-400 mt-0.5">{{ q.full_name }} ({{ q.member_code }}) • {{ q.phone }}</p>
                  </div>
                  <span
                    [class]="q.status === 'open'
                      ? 'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase bg-amber-500/15 text-amber-300'
                      : 'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase bg-emerald-500/15 text-emerald-300'"
                  >
                    {{ q.status }}
                  </span>
                </div>
                <p class="text-xs text-slate-200 bg-slate-950/70 rounded-xl p-3 border border-slate-800">{{ q.message }}</p>
                @if (q.admin_reply) {
                  <p class="text-xs text-emerald-300 bg-emerald-950/30 rounded-xl p-3 border border-emerald-500/30">
                    <strong>Replied:</strong> {{ q.admin_reply }}
                  </p>
                }
                <div class="flex gap-2">
                  <input
                    [(ngModel)]="replyDrafts[q.id]"
                    [name]="'reply_' + q.id"
                    placeholder="Write a reply to member (also notifies via WhatsApp)..."
                    class="flex-1 min-w-0 rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white"
                  />
                  <button
                    type="button"
                    (click)="replyQuery(q)"
                    [disabled]="busy() === 'reply-' + q.id || !(replyDrafts[q.id] || '').trim()"
                    class="shrink-0 inline-flex items-center gap-1.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-3.5 py-2 text-xs cursor-pointer"
                  >
                    <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
                    Reply
                  </button>
                </div>
              </div>
            }
          }
        </div>
      } @else if (subTab() === 'motivation') {
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">
          <div class="lg:col-span-2 space-y-3">
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 flex flex-wrap items-center justify-between gap-3">
              <div>
                <h2 class="text-sm font-bold text-white">Active Greeting Templates</h2>
                <p class="text-xs text-slate-400">Used on member check-in &amp; daily morning WhatsApp blasts</p>
              </div>
              <button type="button" (click)="blastGreetings()" [disabled]="busy() === 'blast-greetings'" class="inline-flex items-center gap-1.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold px-4 py-2.5 text-xs cursor-pointer">
                <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
                {{ busy() === 'blast-greetings' ? 'Sending...' : 'Send Daily Greetings Now' }}
              </button>
            </div>
            @for (tpl of templates(); track tpl.id) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2">
                <div class="flex items-center justify-between gap-2">
                  <div class="flex items-center gap-2">
                    <span class="font-bold text-sm text-white">{{ tpl.title }}</span>
                    <span class="rounded-full bg-slate-800 px-2.5 py-0.5 text-[10px] font-semibold uppercase text-emerald-300">{{ tpl.category }}</span>
                  </div>
                  <div class="flex items-center gap-2">
                    <button type="button" (click)="toggleTemplate(tpl)" [class]="tpl.is_active === 1 ? 'rounded-lg px-2.5 py-1 text-[11px] font-semibold cursor-pointer bg-emerald-500/15 text-emerald-300' : 'rounded-lg px-2.5 py-1 text-[11px] font-semibold cursor-pointer bg-slate-800 text-slate-400'">
                      {{ tpl.is_active === 1 ? 'Active' : 'Paused' }}
                    </button>
                    <button type="button" (click)="deleteTemplate(tpl.id)" class="p-1.5 rounded-lg text-rose-400 hover:bg-rose-500/10 cursor-pointer">
                      <lucide-icon [img]="Trash2Icon" class="w-4 h-4"></lucide-icon>
                    </button>
                  </div>
                </div>
                <p class="text-xs text-slate-300 leading-relaxed">{{ tpl.message_template }}</p>
              </div>
            }
          </div>

          <form (ngSubmit)="createTemplate()" class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3 h-fit">
            <h3 class="text-sm font-bold text-white flex items-center gap-1.5">
              <lucide-icon [img]="PlusIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
              New Motivation Message
            </h3>
            <input required [(ngModel)]="tplTitle" name="tplTitle" placeholder="Title (e.g. Monday Beast Mode)" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
            <select [(ngModel)]="tplCategory" name="tplCategory" aria-label="Motivation template category" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white">
              <option value="morning">Morning</option>
              <option value="strength">Strength</option>
              <option value="consistency">Consistency</option>
              <option value="recovery">Recovery</option>
              <option value="milestone">Milestone</option>
            </select>
            <textarea required rows="4" [(ngModel)]="tplBody" name="tplBody" [placeholder]="'Hey {{name}}, crush your {{goal}} today at {{gymName}}!'" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white"></textarea>
            <button type="submit" [disabled]="busy() === 'create-tpl'" class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold py-2.5 text-xs cursor-pointer">
              {{ busy() === 'create-tpl' ? 'Saving...' : 'Save Template' }}
            </button>
          </form>
        </div>
      } @else if (subTab() === 'announcements') {
        <div class="grid grid-cols-1 lg:grid-cols-3 gap-4">
          <form (ngSubmit)="createAnnouncement()" class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3 h-fit">
            <h2 class="text-sm font-bold text-white flex items-center gap-1.5">
              <lucide-icon [img]="MegaphoneIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
              Create Announcement
            </h2>
            <input required [(ngModel)]="annTitle" name="annTitle" placeholder="Title" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
            <textarea required rows="4" [(ngModel)]="annMessage" name="annMessage" placeholder="Announcement message..." class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white"></textarea>
            <div class="grid grid-cols-2 gap-2">
              <select [(ngModel)]="annAudience" name="annAudience" aria-label="Announcement audience" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white">
                <option value="all">All Members</option>
                <option value="active">Active Only</option>
                <option value="expiring_soon">Expiring Soon</option>
                <option value="expired">Expired</option>
              </select>
              <select [(ngModel)]="annChannel" name="annChannel" aria-label="Announcement channel" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white">
                <option value="whatsapp">WhatsApp</option>
                <option value="both">WhatsApp + App</option>
                <option value="in_app">In-App Only</option>
              </select>
            </div>
            <select [(ngModel)]="annMode" name="annMode" aria-label="Announcement delivery mode" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white">
              <option value="now">Send Immediately</option>
              <option value="schedule">Schedule Auto-Send</option>
              <option value="draft">Save as Draft</option>
            </select>
            @if (annMode === 'schedule') {
              <input required type="datetime-local" [(ngModel)]="annScheduledAt" name="annScheduledAt" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
            }
            <button type="submit" [disabled]="busy() === 'create-ann'" class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold py-2.5 text-xs cursor-pointer">
              {{ annMode === 'now' ? 'Broadcast Now' : annMode === 'schedule' ? 'Schedule Broadcast' : 'Save Draft' }}
            </button>
          </form>

          <div class="lg:col-span-2 space-y-3">
            @for (a of announcements(); track a.id) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h3 class="text-sm font-bold text-white">{{ a.title }}</h3>
                    <p class="text-[11px] text-slate-400">
                      Audience: {{ a.audience }} • Channel: {{ a.channel }} • Status: <span class="uppercase text-emerald-300 font-semibold">{{ a.status }}</span>
                    </p>
                  </div>
                  <div class="flex items-center gap-2">
                    @if (a.status === 'draft' || a.status === 'scheduled') {
                      <button type="button" (click)="sendAnnouncementNow(a.id)" class="inline-flex items-center gap-1 rounded-lg bg-emerald-500 text-slate-950 font-bold px-3 py-1.5 text-xs cursor-pointer">
                        <lucide-icon [img]="SendIcon" class="w-3 h-3"></lucide-icon> Send Now
                      </button>
                    }
                    <button type="button" (click)="deleteAnnouncement(a.id)" class="p-1.5 rounded-lg text-rose-400 hover:bg-rose-500/10 cursor-pointer">
                      <lucide-icon [img]="Trash2Icon" class="w-4 h-4"></lucide-icon>
                    </button>
                  </div>
                </div>
                <p class="text-xs text-slate-300 leading-relaxed">{{ a.message }}</p>
                @if (a.status === 'sent') {
                  <p class="text-[11px] text-emerald-400 flex items-center gap-1">
                    <lucide-icon [img]="CheckCircleIcon" class="w-3.5 h-3.5"></lucide-icon>
                    Sent to {{ a.sent_count }}/{{ a.total_recipients }} recipients
                  </p>
                }
              </div>
            }
          </div>
        </div>
      } @else if (subTab() === 'logs') {
        <div class="space-y-3">
          <div class="flex flex-wrap items-center gap-1.5">
            @for (f of logFilters; track f.id) {
              <button type="button" (click)="setLogFilter(f.id)" [class]="logFilter() === f.id ? 'shrink-0 rounded-xl px-3 py-1.5 text-xs font-semibold cursor-pointer bg-sky-500 text-slate-950' : 'shrink-0 rounded-xl px-3 py-1.5 text-xs font-semibold cursor-pointer bg-slate-900 text-slate-300 border border-slate-800'">
                {{ f.label }}
              </button>
            }
          </div>
          @for (log of logs(); track log.id) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5 space-y-1.5">
              <div class="flex flex-wrap items-center justify-between gap-2 text-xs">
                <div class="flex items-center gap-2">
                  <span class="font-bold text-white">{{ log.recipient_name }}</span>
                  <span class="text-slate-400">{{ log.recipient_phone }}</span>
                </div>
                <div class="flex items-center gap-2">
                  <span class="rounded-full bg-emerald-500/15 px-2 py-0.5 text-[10px] font-semibold uppercase text-emerald-300">{{ log.message_type.replace('_', ' ') }}</span>
                  <span class="text-[11px] text-slate-500">{{ log.created_at.slice(0, 16).replace('T', ' ') }}</span>
                </div>
              </div>
              <p class="text-xs text-slate-300">{{ log.message_body }}</p>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class AutomationPageComponent implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);

  readonly BellRingIcon = BellRing;
  readonly HelpCircleIcon = HelpCircle;
  readonly SparklesIcon = Sparkles;
  readonly MegaphoneIcon = Megaphone;
  readonly MessageSquareIcon = MessageSquare;
  readonly CalendarClockIcon = CalendarClock;
  readonly SendIcon = Send;
  readonly Trash2Icon = Trash2;
  readonly PlusIcon = Plus;
  readonly CheckCircleIcon = CheckCircle2;

  readonly logFilters = [
    { id: 'all', label: 'All' },
    { id: 'renewal_alert', label: 'Renewal Alerts' },
    { id: 'daily_greeting', label: 'Daily Greetings' },
    { id: 'announcement', label: 'Announcements' },
    { id: 'welcome', label: 'Welcome' },
    { id: 'manual', label: 'Direct' },
  ];

  readonly subTab = signal<SubTab>('renewals');
  readonly candidates = signal<RenewalCandidate[]>([]);
  readonly queries = signal<MemberQuery[]>([]);
  readonly templates = signal<MotivationTemplate[]>([]);
  readonly announcements = signal<Announcement[]>([]);
  readonly logs = signal<WhatsAppLog[]>([]);
  readonly logFilter = signal('all');
  readonly loading = signal(true);
  readonly busy = signal<string | null>(null);

  readonly openQueryCount = computed(() => this.queries().filter((q) => q.status === 'open').length);

  replyDrafts: Record<number, string> = {};
  tplTitle = '';
  tplCategory: MotivationTemplate['category'] = 'morning';
  tplBody = '';
  annTitle = '';
  annMessage = '';
  annAudience: Announcement['audience'] = 'all';
  annChannel: Announcement['channel'] = 'whatsapp';
  annMode: 'now' | 'schedule' | 'draft' = 'now';
  annScheduledAt = '';

  ngOnInit() {
    void this.loadAll();
  }

  tabCls(id: SubTab): string {
    return this.subTab() === id
      ? 'shrink-0 inline-flex items-center gap-1.5 rounded-xl px-3.5 py-2.5 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
      : 'shrink-0 inline-flex items-center gap-1.5 rounded-xl px-3.5 py-2.5 text-xs font-semibold transition cursor-pointer bg-slate-900 text-slate-300 border border-slate-800 hover:bg-slate-800';
  }

  async loadAll() {
    try {
      const [rRes, qRes, tRes, aRes, lRes] = await Promise.all([
        this.adminApi.getRenewalAlerts(),
        this.adminApi.getAdminQueries(),
        this.adminApi.getMotivationTemplates(),
        this.adminApi.getAnnouncements(),
        this.adminApi.getWhatsAppLogs(this.logFilter()),
      ]);
      this.candidates.set(rRes.candidates);
      this.queries.set(qRes.queries);
      this.templates.set(tRes.templates);
      this.announcements.set(aRes.announcements);
      this.logs.set(lRes.logs);
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load automation', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  setLogFilter(f: string) {
    this.logFilter.set(f);
    void this.loadAll();
  }

  async blastRenewalAlerts() {
    this.busy.set('blast-renewals');
    try {
      const res = await this.adminApi.sendRenewalAlerts({ force: false });
      if (res.summary) {
        this.toast.show({ message: `Renewal alerts: ${res.summary.sent} sent, ${res.summary.skippedDuplicate} already sent` });
      }
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async sendSingleRenewalAlert(memberId: number, name: string) {
    this.busy.set(`alert-${memberId}`);
    try {
      const res = await this.adminApi.sendRenewalAlerts({ memberId });
      this.toast.show({
        message: res.result?.skippedDuplicate ? `Already sent to ${name} today` : `Sent WhatsApp renewal alert to ${name}`,
      });
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async replyQuery(q: MemberQuery) {
    const reply = (this.replyDrafts[q.id] || '').trim();
    if (!reply) return;
    this.busy.set(`reply-${q.id}`);
    try {
      await this.adminApi.replyAdminQuery(q.id, { reply, status: 'replied', notify_whatsapp: true });
      this.toast.show({ message: `Reply sent to ${q.full_name || 'member'}!` });
      this.replyDrafts[q.id] = '';
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Reply failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async blastGreetings() {
    this.busy.set('blast-greetings');
    try {
      const { summary } = await this.adminApi.sendDailyGreetingsNow(false);
      this.toast.show({ message: `Daily greetings: ${summary.sent} sent, ${summary.skippedDuplicate} already sent today` });
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async createTemplate() {
    this.busy.set('create-tpl');
    try {
      await this.adminApi.createMotivationTemplate({ title: this.tplTitle, category: this.tplCategory, message_template: this.tplBody });
      this.toast.show({ message: 'Motivation template added!' });
      this.tplTitle = '';
      this.tplBody = '';
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async toggleTemplate(tpl: MotivationTemplate) {
    await this.adminApi.updateMotivationTemplate(tpl.id, { is_active: tpl.is_active !== 1 });
    await this.loadAll();
  }

  async deleteTemplate(id: number) {
    await this.adminApi.deleteMotivationTemplate(id);
    this.toast.show({ message: 'Template deleted' });
    await this.loadAll();
  }

  async createAnnouncement() {
    this.busy.set('create-ann');
    try {
      await this.adminApi.createAnnouncement({
        title: this.annTitle,
        message: this.annMessage,
        audience: this.annAudience,
        channel: this.annChannel,
        mode: this.annMode,
        scheduled_at: this.annMode === 'schedule' ? this.annScheduledAt : null,
      });
      this.toast.show({ message: this.annMode === 'now' ? 'Announcement sent!' : 'Saved!' });
      this.annTitle = '';
      this.annMessage = '';
      this.annScheduledAt = '';
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async sendAnnouncementNow(id: number) {
    await this.adminApi.sendAnnouncementNow(id);
    this.toast.show({ message: 'Announcement broadcast completed!' });
    await this.loadAll();
  }

  async deleteAnnouncement(id: number) {
    await this.adminApi.deleteAnnouncement(id);
    this.toast.show({ message: 'Announcement removed' });
    await this.loadAll();
  }
}
