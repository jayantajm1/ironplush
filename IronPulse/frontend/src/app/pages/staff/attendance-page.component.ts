import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AlertTriangle, CheckCircle2, Flame, LogOut, Search, Sparkles, UserCheck, LucideAngularModule } from 'lucide-angular';
import { AdminApiService } from '../../services/admin-api.service';
import { ToastService } from '../../services/toast.service';
import type { AttendanceRecord, CheckInResponse, Member } from '../../models/gym.models';
import { StatusBadgeComponent } from '../../components/status-badge.component';

@Component({
  selector: 'app-attendance-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, StatusBadgeComponent],
  template: `
    <div class="space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="text-xl font-extrabold text-white">Daily Attendance</h1>
          <p class="text-xs text-slate-400">
            {{ date() }} • {{ checkedInCount() }} of {{ members().length }} members checked in today
          </p>
        </div>
        <div class="flex items-center gap-1.5 rounded-xl bg-slate-900 border border-slate-800 p-1">
          @for (tab of filterTabs; track tab.id) {
            <button
              type="button"
              (click)="filter.set(tab.id)"
              [class]="filter() === tab.id
                ? 'rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
                : 'rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-400 hover:text-white'"
            >
              {{ tab.label }}
            </button>
          }
        </div>
      </div>

      @if (lastGreeting(); as lg) {
        <div class="rounded-2xl bg-gradient-to-br from-emerald-500/20 via-slate-900 to-slate-950 border border-emerald-500/40 p-4 space-y-2.5">
          <div class="flex flex-wrap items-center justify-between gap-2">
            <div class="flex items-center gap-2 text-emerald-300 font-bold text-sm">
              <lucide-icon [img]="SparklesIcon" class="w-4 h-4"></lucide-icon>
              Welcome Greeting for {{ lg.member.full_name }}
            </div>
            <span class="inline-flex items-center gap-1 rounded-full bg-amber-500/20 px-2.5 py-0.5 text-xs font-bold text-amber-300">
              <lucide-icon [img]="FlameIcon" class="w-3.5 h-3.5"></lucide-icon>
              {{ lg.member.current_streak }} Day Streak
            </span>
          </div>
          <p class="text-sm text-slate-100 leading-relaxed">“{{ lg.greeting.message }}”</p>
          @if (lg.subscriptionWarning) {
            <div class="flex items-center gap-2 rounded-xl bg-amber-500/15 border border-amber-500/30 px-3 py-2 text-xs text-amber-200">
              <lucide-icon [img]="AlertTriangleIcon" class="w-4 h-4 text-amber-400 shrink-0"></lucide-icon>
              <span>{{ lg.subscriptionWarning }}</span>
            </div>
          }
        </div>
      }

      <div class="flex items-center gap-2.5 rounded-xl bg-slate-900 border border-slate-800 px-3.5 focus-within:border-emerald-500">
        <lucide-icon [img]="SearchIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
        <input
          type="text"
          [ngModel]="search()"
          (ngModelChange)="search.set($event)"
          placeholder="Search member by name, code (GYM-1002), or phone..."
          class="flex-1 min-w-0 bg-transparent py-3 text-sm text-white placeholder:text-slate-500 focus:outline-none"
        />
      </div>

      @if (loading()) {
        <div class="text-sm text-slate-400 py-8 text-center">Loading attendance roster...</div>
      } @else if (filtered().length === 0) {
        <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
          No members match this filter.
        </div>
      } @else {
        <div class="grid grid-cols-1 md:grid-cols-2 gap-3">
          @for (member of filtered(); track member.id) {
            @let rec = recordFor(member.id);
            <div
              [class]="member.checked_in_today
                ? 'rounded-2xl border p-4 flex items-center justify-between gap-3 transition bg-emerald-950/20 border-emerald-500/30'
                : 'rounded-2xl border p-4 flex items-center justify-between gap-3 transition bg-slate-900 border-slate-800'"
            >
              <div class="min-w-0 space-y-1">
                <div class="flex items-center gap-2 flex-wrap">
                  <span class="font-bold text-sm text-white truncate">{{ member.full_name }}</span>
                  <app-status-badge [status]="member.computed_status" [daysRemaining]="member.days_remaining"></app-status-badge>
                </div>
                <p class="text-xs text-slate-400">
                  {{ member.member_code }} • {{ member.plan_name }} • 🔥 {{ member.current_streak }}d streak
                </p>
                @if (rec) {
                  <p class="text-[11px] text-emerald-300 font-mono">
                    In: {{ rec.check_in_time.slice(11, 16) }}
                    {{ rec.check_out_time ? ' • Out: ' + rec.check_out_time.slice(11, 16) : '' }}
                  </p>
                }
              </div>

              <div class="shrink-0">
                @if (!member.checked_in_today) {
                  <button
                    type="button"
                    (click)="checkIn(member)"
                    [disabled]="busyId() === member.id"
                    class="inline-flex items-center gap-1.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 active:scale-95 disabled:opacity-50 text-slate-950 font-bold px-4 py-2.5 text-xs transition cursor-pointer"
                  >
                    <lucide-icon [img]="UserCheckIcon" class="w-4 h-4"></lucide-icon>
                    {{ busyId() === member.id ? '...' : 'Check In' }}
                  </button>
                } @else if (!rec?.check_out_time) {
                  <div class="flex items-center gap-2">
                    <span class="hidden sm:inline-flex items-center gap-1 text-xs text-emerald-400 font-semibold">
                      <lucide-icon [img]="CheckCircleIcon" class="w-4 h-4"></lucide-icon> Present
                    </span>
                    <button
                      type="button"
                      (click)="checkOut(member)"
                      [disabled]="busyId() === member.id"
                      class="inline-flex items-center gap-1 rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 font-semibold px-3 py-2 text-xs transition cursor-pointer"
                    >
                      <lucide-icon [img]="LogOutIcon" class="w-3.5 h-3.5"></lucide-icon>
                      Out
                    </button>
                  </div>
                } @else {
                  <span class="inline-flex items-center gap-1 rounded-xl bg-slate-800/80 px-3 py-2 text-xs text-slate-300">
                    <lucide-icon [img]="CheckCircleIcon" class="w-3.5 h-3.5 text-emerald-400"></lucide-icon>
                    Completed
                  </span>
                }
              </div>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class AttendancePageComponent implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);

  readonly SparklesIcon = Sparkles;
  readonly FlameIcon = Flame;
  readonly AlertTriangleIcon = AlertTriangle;
  readonly SearchIcon = Search;
  readonly UserCheckIcon = UserCheck;
  readonly CheckCircleIcon = CheckCircle2;
  readonly LogOutIcon = LogOut;

  readonly filterTabs = [
    { id: 'all' as const, label: 'All' },
    { id: 'pending' as const, label: 'Pending' },
    { id: 'checked_in' as const, label: 'Checked In' },
  ];

  readonly members = signal<Member[]>([]);
  readonly records = signal<AttendanceRecord[]>([]);
  readonly date = signal('');
  readonly search = signal('');
  readonly filter = signal<'all' | 'pending' | 'checked_in'>('all');
  readonly loading = signal(true);
  readonly busyId = signal<number | null>(null);
  readonly lastGreeting = signal<CheckInResponse | null>(null);

  readonly checkedInCount = computed(() => this.members().filter((m) => m.checked_in_today).length);

  readonly filtered = computed(() => {
    const q = this.search().trim().toLowerCase();
    const f = this.filter();
    return this.members().filter((m) => {
      if (f === 'pending' && m.checked_in_today) return false;
      if (f === 'checked_in' && !m.checked_in_today) return false;
      if (!q) return true;
      return (
        m.full_name.toLowerCase().includes(q) ||
        m.member_code.toLowerCase().includes(q) ||
        m.phone.toLowerCase().includes(q)
      );
    });
  });

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      const res = await this.adminApi.getAttendance();
      this.date.set(res.date);
      this.members.set(res.members);
      this.records.set(res.records);
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load attendance', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  recordFor(memberId: number): AttendanceRecord | undefined {
    return this.records().find((r) => r.member_id === memberId);
  }

  async checkIn(member: Member) {
    this.busyId.set(member.id);
    try {
      const res = await this.adminApi.checkIn(member.id, 'mobile');
      this.lastGreeting.set(res);
      this.toast.show({
        message: res.alreadyCheckedIn
          ? `${member.full_name} is already checked in today`
          : `Checked in ${member.full_name}!`,
      });
      await this.load();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Check-in failed', type: 'error' });
    } finally {
      this.busyId.set(null);
    }
  }

  async checkOut(member: Member) {
    this.busyId.set(member.id);
    try {
      await this.adminApi.checkOut(member.id);
      this.toast.show({ message: `Checked out ${member.full_name}` });
      await this.load();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Check-out failed', type: 'error' });
    } finally {
      this.busyId.set(null);
    }
  }
}
