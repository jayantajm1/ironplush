import { Component, OnInit, inject, signal } from '@angular/core';
import { Calendar, Clock, Flame, Sparkles, Timer, LucideAngularModule } from 'lucide-angular';
import { MemberPortalApiService } from '../../services/member-portal-api.service';
import { ToastService } from '../../services/toast.service';
import type { MemberAttendanceStats } from '../../models/gym.models';

@Component({
  selector: 'app-member-attendance-page',
  standalone: true,
  imports: [LucideAngularModule],
  template: `
    @if (loading()) {
      <div class="py-8 text-center text-sm text-slate-400">Loading attendance...</div>
    } @else {
      @if (data(); as d) {
      <div class="space-y-4">
        <div>
          <h1 class="text-xl font-extrabold text-white">My Attendance &amp; Workout Time</h1>
          <p class="text-xs text-slate-400">
            Track every gym visit, check-in/out times, and total workout hours
          </p>
        </div>

        <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
            <div class="flex items-center justify-between text-xs text-slate-400">
              <span>Streak</span>
              <lucide-icon [img]="FlameIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
            </div>
            <p class="mt-1.5 text-2xl font-extrabold text-amber-300">{{ d.summary.currentStreak }}d</p>
          </div>
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
            <div class="flex items-center justify-between text-xs text-slate-400">
              <span>This Week</span>
              <lucide-icon [img]="CalendarIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
            </div>
            <p class="mt-1.5 text-2xl font-extrabold text-white">{{ d.summary.thisWeekCount }}</p>
          </div>
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
            <div class="flex items-center justify-between text-xs text-slate-400">
              <span>This Month</span>
              <lucide-icon [img]="CalendarIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
            </div>
            <p class="mt-1.5 text-2xl font-extrabold text-white">{{ d.summary.thisMonthCount }}</p>
          </div>
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
            <div class="flex items-center justify-between text-xs text-slate-400">
              <span>Avg Workout</span>
              <lucide-icon [img]="TimerIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
            </div>
            <p class="mt-1.5 text-2xl font-extrabold text-white">
              {{ d.summary.avgWorkoutMinutes > 0 ? d.summary.avgWorkoutMinutes + 'm' : '--' }}
            </p>
            <p class="text-[10px] text-slate-400">Total: {{ formatDuration(d.summary.totalWorkoutMinutes) }}</p>
          </div>
        </div>

        @if (d.records.length === 0) {
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
            No gym check-ins recorded yet. Tap Check In on your Home tab when you arrive!
          </div>
        } @else {
          <div class="space-y-2.5">
            @for (rec of d.records; track rec.id) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <div class="flex items-center gap-2">
                    <span class="font-mono text-sm font-bold text-white">{{ rec.attendance_date }}</span>
                    <span class="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] uppercase text-slate-300">{{ rec.source }}</span>
                  </div>
                  <span
                    [class]="rec.duration_minutes !== null
                      ? 'inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-semibold bg-emerald-500/15 text-emerald-300'
                      : 'inline-flex items-center gap-1 rounded-full px-2.5 py-0.5 text-xs font-semibold bg-sky-500/15 text-sky-300'"
                  >
                    <lucide-icon [img]="ClockIcon" class="w-3 h-3"></lucide-icon>
                    {{ formatDuration(rec.duration_minutes) }}
                  </span>
                </div>
                <p class="text-xs text-slate-300 font-mono">
                  Check-In: {{ rec.check_in_time.slice(11, 16) }}
                  {{ rec.check_out_time ? ' • Check-Out: ' + rec.check_out_time.slice(11, 16) : '' }}
                </p>
                @if (rec.greeting_shown) {
                  <p class="text-[11px] text-emerald-300/90 flex items-center gap-1.5">
                    <lucide-icon [img]="SparklesIcon" class="w-3 h-3 shrink-0"></lucide-icon>
                    {{ rec.greeting_shown }}
                  </p>
                }
              </div>
            }
          </div>
        }
      </div>
      }
    }
  `,
})
export class MemberAttendancePageComponent implements OnInit {
  private readonly memberApi = inject(MemberPortalApiService);
  private readonly toast = inject(ToastService);

  readonly FlameIcon = Flame;
  readonly CalendarIcon = Calendar;
  readonly TimerIcon = Timer;
  readonly ClockIcon = Clock;
  readonly SparklesIcon = Sparkles;

  readonly data = signal<MemberAttendanceStats | null>(null);
  readonly loading = signal(true);

  ngOnInit() {
    this.memberApi.getAttendance()
      .then((res) => this.data.set(res))
      .catch((err) => this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load attendance', type: 'error' }))
      .finally(() => this.loading.set(false));
  }

  formatDuration(mins: number | null): string {
    if (mins === null) return 'In Gym / Not Checked Out';
    if (mins < 60) return `${mins} min`;
    const h = Math.floor(mins / 60);
    const m = mins % 60;
    return m > 0 ? `${h}h ${m}m` : `${h}h`;
  }
}
