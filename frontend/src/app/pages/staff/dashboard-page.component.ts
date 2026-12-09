import { Component, OnInit, inject, output, signal } from '@angular/core';
import {
  Activity,
  AlertCircle,
  CalendarClock,
  CheckCircle2,
  IndianRupee,
  Megaphone,
  MessageSquare,
  RefreshCw,
  Send,
  Sparkles,
  TrendingUp,
  UserCheck,
  Users,
  LucideAngularModule,
} from 'lucide-angular';
import { ApiService } from '../../services/api.service';
import type { DashboardData, RenewalCandidate } from '../../models/gym.models';
import { StatusBadgeComponent } from '../../components/status-badge.component';

@Component({
  selector: 'app-dashboard-page',
  standalone: true,
  imports: [LucideAngularModule, StatusBadgeComponent],
  template: `
    @if (loading() && !data()) {
      <div class="space-y-4 animate-pulse">
        <div class="h-32 rounded-2xl bg-slate-900"></div>
        <div class="grid grid-cols-2 lg:grid-cols-4 gap-3">
          @for (i of [1, 2, 3, 4]; track i) {
            <div class="h-24 rounded-2xl bg-slate-900"></div>
          }
        </div>
      </div>
    } @else {
      @if (data(); as d) {
      <div class="space-y-5">
        <section class="rounded-2xl bg-gradient-to-br from-emerald-500/20 via-slate-900 to-teal-950/50 border border-emerald-500/30 p-4 sm:p-5">
          <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4">
            <div class="space-y-1.5">
              <div class="inline-flex items-center gap-1.5 text-xs font-semibold uppercase tracking-wider text-emerald-300">
                <lucide-icon [img]="SparklesIcon" class="w-3.5 h-3.5"></lucide-icon>
                Daily Greeting &amp; Motivation • {{ d.dailyMotivationSpotlight.title }}
              </div>
              <p class="text-sm sm:text-base text-slate-100 font-medium leading-relaxed">
                “{{ d.dailyMotivationSpotlight.message }}”
              </p>
            </div>
            <div class="flex flex-wrap gap-2 shrink-0">
              <button
                type="button"
                (click)="sendGreetings()"
                [disabled]="busyAction() === 'greetings'"
                class="inline-flex items-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-4 py-2.5 text-xs sm:text-sm transition cursor-pointer"
              >
                <lucide-icon [img]="SendIcon" class="w-4 h-4"></lucide-icon>
                {{ busyAction() === 'greetings' ? 'Sending...' : 'Blast Daily Greeting' }}
              </button>
              <button
                type="button"
                (click)="navigate.emit('attendance')"
                class="inline-flex items-center gap-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-white font-semibold px-4 py-2.5 text-xs sm:text-sm transition cursor-pointer"
              >
                <lucide-icon [img]="UserCheckIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
                Mark Attendance
              </button>
              <button
                type="button"
                (click)="navigate.emit('history')"
                class="inline-flex items-center gap-2 rounded-xl bg-slate-800 hover:bg-slate-700 text-white font-semibold px-4 py-2.5 text-xs sm:text-sm transition cursor-pointer"
              >
                <lucide-icon [img]="ActivityIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
                User History
              </button>
            </div>
          </div>
        </section>

        <section class="grid grid-cols-2 lg:grid-cols-5 gap-3">
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4">
            <div class="flex items-center justify-between text-slate-400 text-xs">
              <span>Active Members</span>
              <lucide-icon [img]="UsersIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
            </div>
            <p class="mt-2 text-2xl font-extrabold text-white">{{ d.kpis.activeMembers }}</p>
            <p class="text-[11px] text-slate-400 mt-0.5">of {{ d.kpis.totalMembers }} total</p>
          </div>
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4">
            <div class="flex items-center justify-between text-slate-400 text-xs">
              <span>Today Check-Ins</span>
              <lucide-icon [img]="UserCheckIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
            </div>
            <p class="mt-2 text-2xl font-extrabold text-white">{{ d.kpis.todayCheckins }}</p>
            <p class="text-[11px] text-sky-300 mt-0.5">{{ d.kpis.attendanceRate }}% turnout</p>
          </div>
          <div class="rounded-2xl bg-slate-900 border border-amber-500/30 p-4">
            <div class="flex items-center justify-between text-amber-300 text-xs font-medium">
              <span>Expiring ≤ {{ d.settings.renewal_alert_days_before }}d</span>
              <lucide-icon [img]="AlertCircleIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
            </div>
            <p class="mt-2 text-2xl font-extrabold text-amber-300">{{ d.kpis.expiringSoonCount }}</p>
            <p class="text-[11px] text-slate-400 mt-0.5">{{ d.kpis.expiredCount }} expired</p>
          </div>
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4">
            <div class="flex items-center justify-between text-slate-400 text-xs">
              <span>WhatsApp Today</span>
              <lucide-icon [img]="MessageSquareIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
            </div>
            <p class="mt-2 text-2xl font-extrabold text-white">{{ d.kpis.whatsappSentToday }}</p>
            <p class="text-[11px] text-slate-400 mt-0.5 uppercase">{{ d.settings.whatsapp_provider }}</p>
          </div>
          <div class="col-span-2 lg:col-span-1 rounded-2xl bg-slate-900 border border-slate-800 p-4">
            <div class="flex items-center justify-between text-slate-400 text-xs">
              <span>Month Revenue</span>
              <lucide-icon [img]="RupeeIcon" class="w-4 h-4 text-teal-400"></lucide-icon>
            </div>
            <p class="mt-2 text-2xl font-extrabold text-white">
              {{ d.settings.currency_symbol }}{{ d.kpis.monthlyRevenue.toLocaleString() }}
            </p>
            <p class="text-[11px] text-slate-400 mt-0.5">Subscriptions &amp; renewals</p>
          </div>
        </section>

        <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">
          <section class="lg:col-span-2 rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-4">
            <div class="flex items-center justify-between gap-2">
              <div>
                <h2 class="text-base font-bold text-white flex items-center gap-2">
                  <lucide-icon [img]="CalendarClockIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
                  {{ d.settings.renewal_alert_days_before }}-Day WhatsApp Renewal Alerts
                </h2>
                <p class="text-xs text-slate-400">
                  Members ending within {{ d.settings.renewal_alert_days_before }} days get automatic WhatsApp alerts
                </p>
              </div>
              <button type="button" (click)="navigate.emit('automation')" class="text-xs font-semibold text-emerald-400 cursor-pointer">
                Manage All →
              </button>
            </div>

            @if (d.expiringSoonMembers.length === 0) {
              <div class="rounded-xl bg-slate-950/60 border border-slate-800 p-6 text-center text-sm text-slate-400">
                All subscriptions are healthy! No members expiring in the next {{ d.settings.renewal_alert_days_before }} days.
              </div>
            } @else {
              <div class="space-y-3">
                @for (m of d.expiringSoonMembers; track m.id) {
                  <div class="rounded-xl bg-slate-950/80 border border-slate-800 p-3.5 space-y-2.5">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <div>
                        <div class="flex items-center gap-2">
                          <span class="font-bold text-sm text-white">{{ m.full_name }}</span>
                          <app-status-badge [status]="m.computed_status" [daysRemaining]="m.days_remaining"></app-status-badge>
                        </div>
                        <p class="text-xs text-slate-400 mt-0.5">
                          {{ m.phone }} • {{ m.plan_name }} • Ends {{ m.subscription_end }}
                        </p>
                      </div>
                      <div class="flex items-center gap-2">
                        <button
                          type="button"
                          (click)="sendRenewalAlert(m)"
                          [disabled]="busyAction() === 'alert-' + m.id"
                          class="inline-flex items-center gap-1.5 rounded-lg bg-amber-500/15 hover:bg-amber-500/25 border border-amber-500/30 px-3 py-1.5 text-xs font-semibold text-amber-300 transition cursor-pointer"
                        >
                          <lucide-icon [img]="MessageSquareIcon" class="w-3.5 h-3.5"></lucide-icon>
                          {{ m.already_sent_today ? 'Sent Today' : 'Send WhatsApp' }}
                        </button>
                        <button
                          type="button"
                          (click)="quickRenew(m)"
                          [disabled]="busyAction() === 'renew-' + m.id"
                          class="inline-flex items-center gap-1.5 rounded-lg bg-emerald-500 hover:bg-emerald-400 px-3 py-1.5 text-xs font-bold text-slate-950 transition cursor-pointer"
                        >
                          <lucide-icon [img]="RefreshCwIcon" class="w-3.5 h-3.5"></lucide-icon>
                          Renew
                        </button>
                      </div>
                    </div>
                    <p class="text-xs text-slate-300 bg-slate-900/90 rounded-lg px-3 py-2 border border-slate-800/80">
                      “{{ m.preview_message }}”
                    </p>
                  </div>
                }
              </div>
            }
          </section>

          <div class="space-y-5">
            <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-3">
              <h2 class="text-sm font-bold text-white flex items-center gap-2">
                <lucide-icon [img]="TrendingUpIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
                7-Day Attendance Trend
              </h2>
              <div class="flex items-end justify-between gap-2 h-32 pt-4">
                @for (point of d.attendanceTrend; track point.date) {
                  <div class="flex-1 flex flex-col items-center gap-1.5 h-full justify-end">
                    <span class="text-[11px] font-semibold text-slate-300">{{ point.count }}</span>
                    <div
                      class="w-full max-w-[28px] rounded-t-lg bg-gradient-to-t from-emerald-600 to-sky-400 transition-all"
                      [style.height.%]="trendPct(point.count)"
                    ></div>
                    <span class="text-[10px] text-slate-500">{{ point.date.slice(5) }}</span>
                  </div>
                }
              </div>
            </section>

            <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-3">
              <div class="flex items-center justify-between">
                <h2 class="text-sm font-bold text-white flex items-center gap-2">
                  <lucide-icon [img]="MegaphoneIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
                  Scheduled Broadcasts
                </h2>
                <button type="button" (click)="navigate.emit('automation')" class="text-xs font-semibold text-emerald-400 cursor-pointer">
                  New +
                </button>
              </div>
              @if (d.upcomingAnnouncements.length === 0) {
                <p class="text-xs text-slate-400">No upcoming scheduled announcements.</p>
              } @else {
                <div class="space-y-2">
                  @for (a of d.upcomingAnnouncements; track a.id) {
                    <div class="rounded-xl bg-slate-950/70 border border-slate-800 p-3 space-y-1">
                      <p class="text-xs font-bold text-white">{{ a.title }}</p>
                      <p class="text-[11px] text-slate-400 line-clamp-2">{{ a.message }}</p>
                      <p class="text-[10px] text-purple-300 font-medium">
                        Auto-send: {{ a.scheduled_at?.replace('T', ' ') }} • Audience: {{ a.audience }}
                      </p>
                    </div>
                  }
                </div>
              }
            </section>

            <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-3">
              <h2 class="text-sm font-bold text-white flex items-center gap-2">
                <lucide-icon [img]="CheckCircleIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
                Recent Check-Ins Today
              </h2>
              @if (d.todayAttendance.length === 0) {
                <p class="text-xs text-slate-400">No check-ins recorded today yet.</p>
              } @else {
                <div class="space-y-2 max-h-48 overflow-y-auto pr-1">
                  @for (rec of d.todayAttendance.slice(0, 6); track rec.id) {
                    <div class="flex items-center justify-between rounded-xl bg-slate-950/70 px-3 py-2 border border-slate-800/80">
                      <div>
                        <p class="text-xs font-semibold text-white">{{ rec.full_name }}</p>
                        <p class="text-[10px] text-slate-400">{{ rec.member_code }} • via {{ rec.source }}</p>
                      </div>
                      <span class="text-[11px] font-mono text-emerald-300">{{ rec.check_in_time.slice(11, 16) }}</span>
                    </div>
                  }
                </div>
              }
            </section>
          </div>
        </div>
      </div>
      }
    }
  `,
})
export class DashboardPageComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly navigate = output<'dashboard' | 'attendance' | 'members' | 'history' | 'automation' | 'settings'>();
  readonly toast = output<{ message: string; type?: 'success' | 'error' }>();

  readonly ActivityIcon = Activity;

  readonly SparklesIcon = Sparkles;
  readonly SendIcon = Send;
  readonly UserCheckIcon = UserCheck;
  readonly UsersIcon = Users;
  readonly AlertCircleIcon = AlertCircle;
  readonly MessageSquareIcon = MessageSquare;
  readonly RupeeIcon = IndianRupee;
  readonly CalendarClockIcon = CalendarClock;
  readonly RefreshCwIcon = RefreshCw;
  readonly TrendingUpIcon = TrendingUp;
  readonly MegaphoneIcon = Megaphone;
  readonly CheckCircleIcon = CheckCircle2;

  readonly data = signal<DashboardData | null>(null);
  readonly loading = signal(true);
  readonly busyAction = signal<string | null>(null);

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      this.data.set(await this.api.getDashboard());
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to load dashboard', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  trendPct(count: number): number {
    const d = this.data();
    if (!d) return 10;
    const maxTrend = Math.max(1, ...d.attendanceTrend.map((p) => p.count));
    return Math.max(10, Math.round((count / maxTrend) * 100));
  }

  async sendGreetings() {
    this.busyAction.set('greetings');
    try {
      const { summary } = await this.api.sendDailyGreetingsNow(false);
      this.toast.emit({ message: `Daily greetings: ${summary.sent} sent, ${summary.skippedDuplicate} already sent today` });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to send greetings', type: 'error' });
    } finally {
      this.busyAction.set(null);
    }
  }

  async sendRenewalAlert(candidate: RenewalCandidate) {
    this.busyAction.set(`alert-${candidate.id}`);
    try {
      const res = await this.api.sendRenewalAlerts({ memberId: candidate.id });
      this.toast.emit({
        message: res.result?.skippedDuplicate
          ? `Renewal alert already sent today to ${candidate.full_name}`
          : `WhatsApp renewal alert sent to ${candidate.full_name}`,
      });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to send alert', type: 'error' });
    } finally {
      this.busyAction.set(null);
    }
  }

  async quickRenew(candidate: RenewalCandidate) {
    this.busyAction.set(`renew-${candidate.id}`);
    try {
      const res = await this.api.renewMember(candidate.id, {});
      this.toast.emit({ message: `${candidate.full_name} renewed until ${res.newEnd} & WhatsApp confirmation sent!` });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Renewal failed', type: 'error' });
    } finally {
      this.busyAction.set(null);
    }
  }
}
