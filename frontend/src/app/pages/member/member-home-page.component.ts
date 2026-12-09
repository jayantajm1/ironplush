import { Component, OnInit, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  AlertTriangle,
  Award,
  CheckCircle2,
  Clock,
  Droplets,
  Dumbbell,
  Flame,
  LogOut,
  Megaphone,
  Pencil,
  Scale,
  Sparkles,
  Target,
  UserCheck,
  Utensils,
  LucideAngularModule,
} from 'lucide-angular';
import { ApiService } from '../../services/api.service';
import type { MemberOverview, ProgressLog } from '../../models/gym.models';
import { StatusBadgeComponent } from '../../components/status-badge.component';
import type { MemberHistorySection } from './member-attendance-page.component';

@Component({
  selector: 'app-member-home-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, StatusBadgeComponent],
  template: `
    @if (loading() && !data()) {
      <div class="space-y-4 animate-pulse">
        <div class="h-40 rounded-2xl bg-slate-900"></div>
        <div class="h-28 rounded-2xl bg-slate-900"></div>
      </div>
    } @else {
      @if (data(); as d) {
      <div class="space-y-4">
        <!-- Digital Membership Card -->
        <section class="rounded-2xl bg-gradient-to-br from-emerald-500/20 via-slate-900 to-teal-950/60 border border-emerald-500/30 p-4 sm:p-5 space-y-3">
          <div class="flex items-start justify-between gap-2">
            <div class="min-w-0">
              <p class="text-[11px] font-bold uppercase tracking-wider text-emerald-300">
                {{ d.gymName }} • Member Pass
              </p>
              <h1 class="text-xl font-extrabold text-white mt-0.5 truncate">{{ d.member.full_name }}</h1>
              <div class="flex flex-wrap items-center gap-1.5 mt-1">
                <span class="rounded-md bg-slate-950/80 border border-slate-800 px-2 py-0.5 text-[11px] font-mono text-slate-200">
                  {{ d.member.member_code }}
                </span>
                <span class="rounded-md bg-emerald-500/10 border border-emerald-500/20 px-2 py-0.5 text-[11px] font-medium text-emerald-200">
                  Goal: {{ d.member.goal }}
                </span>
              </div>
            </div>
            <div class="shrink-0">
              <app-status-badge [status]="d.member.computed_status" [daysRemaining]="d.member.days_remaining"></app-status-badge>
            </div>
          </div>

          <div class="grid grid-cols-3 gap-2 rounded-xl bg-slate-950/70 border border-slate-800/80 p-3 text-xs">
            <div class="min-w-0">
              <span class="text-[10px] text-slate-400 block">Plan</span>
              <span class="font-bold text-white truncate block">{{ d.member.plan_name || 'Standard' }}</span>
              @if (d.member.plan_duration_days) {
                <span class="text-[10px] text-slate-400 block">{{ d.member.plan_duration_days }}d cycle</span>
              }
            </div>
            <div class="min-w-0">
              <span class="text-[10px] text-slate-400 block">Valid Until</span>
              <span class="font-mono text-slate-200 block">{{ d.member.subscription_end }}</span>
              <span class="text-[10px] text-slate-400 block">
                {{ d.member.days_remaining >= 0 ? d.member.days_remaining + 'd left' : 'Expired' }}
              </span>
            </div>
            <div>
              <span class="text-[10px] text-slate-400 block">Daily Streak</span>
              <span class="font-bold text-amber-300 inline-flex items-center gap-1">
                <lucide-icon [img]="FlameIcon" class="w-3.5 h-3.5"></lucide-icon> {{ d.member.current_streak }}d
              </span>
            </div>
          </div>

          @if (d.member.computed_status === 'expiring_soon' || d.member.computed_status === 'expired') {
            <div class="flex items-center justify-between gap-2 rounded-xl bg-amber-500/15 border border-amber-500/30 px-3 py-2 text-xs text-amber-200">
              <div class="flex items-center gap-2">
                <lucide-icon [img]="AlertTriangleIcon" class="w-4 h-4 text-amber-400 shrink-0"></lucide-icon>
                <span>
                  {{ d.member.computed_status === 'expired'
                    ? 'Your membership has expired. Contact front desk to renew!'
                    : 'Membership ends in ' + d.member.days_remaining + ' day(s) (' + d.member.subscription_end + ').' }}
                </span>
              </div>
              <button
                type="button"
                (click)="navigate.emit('support')"
                class="shrink-0 rounded-lg bg-amber-500 text-slate-950 font-bold px-2.5 py-1 text-[11px] cursor-pointer"
              >
                Renew Help
              </button>
            </div>
          }
        </section>

        <!-- Today's Gym Session -->
        <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
          <div class="flex items-center justify-between">
            <h2 class="text-sm font-bold text-white flex items-center gap-2">
              <lucide-icon [img]="ClockIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
              Today’s Gym Session
            </h2>
            <button type="button" (click)="navigate.emit('attendance')" class="text-xs font-semibold text-emerald-400 cursor-pointer">
              History →
            </button>
          </div>

          @if (!d.todayAttendance) {
            <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-xl bg-slate-950/70 border border-slate-800 p-3.5">
              <p class="text-xs text-slate-300">
                Tap Check In when you arrive at the gym to start tracking your workout time &amp; streak.
              </p>
              <button
                type="button"
                (click)="checkIn()"
                [disabled]="busy() === 'checkin'"
                class="inline-flex items-center justify-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold px-5 py-3 text-xs transition cursor-pointer shrink-0"
              >
                <lucide-icon [img]="UserCheckIcon" class="w-4 h-4"></lucide-icon>
                {{ busy() === 'checkin' ? 'Checking In...' : 'Check In Now' }}
              </button>
            </div>
          } @else if (!d.todayAttendance.check_out_time) {
            <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-3 rounded-xl bg-emerald-950/30 border border-emerald-500/30 p-3.5">
              <div>
                <p class="text-xs font-bold text-emerald-300 flex items-center gap-1.5">
                  <span class="h-2 w-2 rounded-full bg-emerald-400 animate-pulse"></span>
                  Checked in at {{ d.todayAttendance.check_in_time.slice(11, 16) }}
                </p>
                <p class="text-[11px] text-slate-400 mt-0.5">
                  Tap Check Out when finished to save your workout duration.
                </p>
              </div>
              <button
                type="button"
                (click)="checkOut()"
                [disabled]="busy() === 'checkout'"
                class="inline-flex items-center justify-center gap-2 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold px-4 py-2.5 text-xs transition cursor-pointer shrink-0"
              >
                <lucide-icon [img]="LogOutIcon" class="w-4 h-4"></lucide-icon>
                {{ busy() === 'checkout' ? 'Saving...' : 'Finish & Check Out' }}
              </button>
            </div>
          } @else {
            <div class="flex flex-wrap items-center justify-between gap-2 rounded-xl bg-slate-950/70 border border-slate-800 p-3.5 text-xs">
              <div class="flex items-center gap-2 text-emerald-300 font-semibold">
                <lucide-icon [img]="CheckCircleIcon" class="w-4 h-4 shrink-0"></lucide-icon>
                Completed today ({{ d.todayAttendance.check_in_time.slice(11, 16) }} → {{ d.todayAttendance.check_out_time.slice(11, 16) }})
              </div>
              <span class="shrink-0 rounded-lg bg-sky-500/15 px-2.5 py-1 font-bold text-sky-300">
                {{ formatMinutes(d.todayAttendance.duration_minutes) }}
              </span>
            </div>
          }
        </section>

        <!-- Plan Shortcuts -->
        <section class="grid grid-cols-2 gap-3">
          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
            <button
              type="button"
              (click)="navigate.emit('plans')"
              class="w-full text-left space-y-1.5 cursor-pointer group"
            >
              <div class="flex items-center justify-between text-emerald-400">
                <lucide-icon [img]="DumbbellIcon" class="w-5 h-5"></lucide-icon>
                <span class="text-xs font-bold">{{ d.planProgress.workoutDone }}/{{ d.planProgress.workoutTotal }}</span>
              </div>
              <p class="text-sm font-bold text-white group-hover:text-emerald-300 transition">Workout Plan</p>
              <p class="text-[11px] text-slate-400">
                {{ d.todayAttendance?.check_out_time && d.planProgress.workoutDone === 0
                  ? 'Session done • Tap to log sets'
                  : 'Tap to check off exercises' }}
              </p>
            </button>
            <button
              type="button"
              (click)="openHistory.emit('workout')"
              class="text-[11px] font-semibold text-emerald-400 hover:text-emerald-300 cursor-pointer"
            >
              Workout History →
            </button>
          </div>

          <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
            <button
              type="button"
              (click)="navigate.emit('plans')"
              class="w-full text-left space-y-1.5 cursor-pointer group"
            >
              <div class="flex items-center justify-between text-amber-400">
                <lucide-icon [img]="UtensilsIcon" class="w-5 h-5"></lucide-icon>
                <span class="text-xs font-bold">{{ d.planProgress.mealsDone }}/{{ d.planProgress.mealsTotal }}</span>
              </div>
              <p class="text-sm font-bold text-white group-hover:text-amber-300 transition">Daily Meal Plan</p>
              <p class="text-[11px] text-slate-400">Macros, protein &amp; meal log</p>
            </button>
            <button
              type="button"
              (click)="openHistory.emit('diet')"
              class="text-[11px] font-semibold text-amber-400 hover:text-amber-300 cursor-pointer"
            >
              Diet History →
            </button>
          </div>
        </section>

        <!-- Weekly Goal -->
        <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
          <div class="flex items-center justify-between gap-2">
            <div>
              <h2 class="text-sm font-bold text-white flex items-center gap-2">
                <lucide-icon [img]="TargetIcon" class="w-4 h-4 text-emerald-400 shrink-0"></lucide-icon>
                Weekly Goal ({{ d.weeklyGoal.completedWorkouts }}/{{ d.weeklyGoal.targetWorkouts }} workouts)
              </h2>
              <p class="text-[11px] text-slate-400 mt-0.5">
                This week (Mon–Sun: {{ d.weeklyGoal.weekStart.slice(5) }} to {{ d.weeklyGoal.weekEnd.slice(5) }})
              </p>
            </div>
            <button
              type="button"
              (click)="editingGoal.set(!editingGoal())"
              class="inline-flex items-center gap-1 text-xs font-semibold text-sky-400 shrink-0 cursor-pointer"
            >
              <lucide-icon [img]="PencilIcon" class="w-3.5 h-3.5"></lucide-icon>
              {{ editingGoal() ? 'Cancel' : 'Edit Goal' }}
            </button>
          </div>

          <div class="w-full h-2.5 rounded-full bg-slate-800 overflow-hidden">
            <div
              class="h-full rounded-full bg-gradient-to-r from-emerald-500 to-sky-400 transition-all"
              [style.width.%]="goalPct()"
            ></div>
          </div>

          <div class="flex flex-wrap items-center justify-between gap-2 text-xs text-slate-300">
            <span>{{ d.weeklyGoal.goalNote }}</span>
            @if (d.weeklyGoal.currentWeightKg || d.weeklyGoal.targetWeightKg) {
              <span class="text-emerald-300 font-semibold">
                Weight: {{ d.weeklyGoal.currentWeightKg ?? '--' }} kg → {{ d.weeklyGoal.targetWeightKg ?? '--' }} kg
              </span>
            }
          </div>

          @if (editingGoal()) {
            <form (ngSubmit)="saveGoal()" class="pt-3 border-t border-slate-800 space-y-3">
              <div class="grid grid-cols-3 gap-2">
                <div>
                  <label class="block text-[11px] text-slate-400 mb-1">Workouts / wk</label>
                  <input type="number" min="1" max="7" [(ngModel)]="targetWorkouts" name="targetWorkouts" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                </div>
                <div>
                  <label class="block text-[11px] text-slate-400 mb-1">Current (kg)</label>
                  <input type="number" step="0.1" [(ngModel)]="currentWeight" name="currentWeight" placeholder="72.5" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                </div>
                <div>
                  <label class="block text-[11px] text-slate-400 mb-1">Target (kg)</label>
                  <input type="number" step="0.1" [(ngModel)]="targetWeight" name="targetWeight" placeholder="68.0" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                </div>
              </div>
              <div>
                <label class="block text-[11px] text-slate-400 mb-1">Weekly Focus Note</label>
                <input [(ngModel)]="goalNote" name="goalNote" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              </div>
              <button type="submit" [disabled]="busy() === 'goal'" class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold py-2.5 text-xs cursor-pointer">
                {{ busy() === 'goal' ? 'Saving...' : 'Save Weekly Goal' }}
              </button>
            </form>
          }
        </section>

        <!-- Log Body Weight, Water & PRs -->
        <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
          <h2 class="text-sm font-bold text-white flex items-center gap-2">
            <lucide-icon [img]="AwardIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
            Log Body Weight, Water &amp; PRs
          </h2>
          <form (ngSubmit)="logProgress()" class="space-y-3">
            <div class="grid grid-cols-2 gap-2.5">
              <div>
                <label for="member-weight-input" class="block text-[11px] font-medium text-slate-300 mb-1">
                  Body Weight (kg)
                </label>
                <div class="flex items-center gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 focus-within:border-emerald-500">
                  <lucide-icon [img]="ScaleIcon" class="w-3.5 h-3.5 text-slate-400 shrink-0"></lucide-icon>
                  <input
                    id="member-weight-input"
                    type="number"
                    step="0.1"
                    [(ngModel)]="logWeight"
                    name="logWeight"
                    placeholder="e.g. 68.5"
                    class="flex-1 min-w-0 bg-transparent py-2 text-xs text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>
              <div>
                <label for="member-water-input" class="block text-[11px] font-medium text-slate-300 mb-1">
                  Water Intake (L)
                </label>
                <div class="flex items-center gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 focus-within:border-emerald-500">
                  <lucide-icon [img]="DropletsIcon" class="w-3.5 h-3.5 text-sky-400 shrink-0"></lucide-icon>
                  <input
                    id="member-water-input"
                    type="number"
                    step="0.5"
                    [(ngModel)]="logWater"
                    name="logWater"
                    placeholder="e.g. 3.0"
                    class="flex-1 min-w-0 bg-transparent py-2 text-xs text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>
            </div>
            <div>
              <label for="member-pr-input" class="block text-[11px] font-medium text-slate-300 mb-1">
                PR or Workout Note
              </label>
              <div class="flex gap-2">
                <input
                  id="member-pr-input"
                  [(ngModel)]="logNotes"
                  name="logNotes"
                  placeholder="e.g. Bench press 60kg x 8 reps"
                  class="flex-1 min-w-0 rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white placeholder:text-slate-500 focus:outline-none focus:border-emerald-500"
                />
                <button
                  type="submit"
                  [disabled]="busy() === 'progress'"
                  class="shrink-0 rounded-xl bg-purple-500 hover:bg-purple-400 text-slate-950 font-bold px-4 py-2 text-xs cursor-pointer"
                >
                  Log
                </button>
              </div>
            </div>
          </form>

          @if (progressLogs().length > 0) {
            <div class="space-y-1.5 pt-1">
              @for (pl of progressLogs().slice(0, 3); track pl.id) {
                <div class="flex items-center justify-between rounded-lg bg-slate-950/70 px-3 py-1.5 text-[11px] text-slate-300">
                  <span>
                    {{ pl.weight_kg ? pl.weight_kg + 'kg ' : '' }}
                    {{ pl.water_liters ? '💧 ' + pl.water_liters + 'L ' : '' }}
                    {{ pl.notes }}
                  </span>
                  <span class="text-slate-500 font-mono">{{ pl.log_date }}</span>
                </div>
              }
            </div>
          }
        </section>

        <!-- Daily Motivation -->
        <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
          <div class="flex items-center gap-1.5 text-xs font-bold uppercase tracking-wider text-emerald-300">
            <lucide-icon [img]="SparklesIcon" class="w-3.5 h-3.5"></lucide-icon>
            Daily Motivation • {{ d.dailyMotivation.title }}
          </div>
          <p class="text-xs sm:text-sm text-slate-200 leading-relaxed">
            “{{ d.dailyMotivation.message }}”
          </p>
        </section>

        @if (d.announcements.length > 0) {
          <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
            <h2 class="text-sm font-bold text-white flex items-center gap-2">
              <lucide-icon [img]="MegaphoneIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
              Gym Announcements
            </h2>
            @for (a of d.announcements.slice(0, 3); track a.id) {
              <div class="rounded-xl bg-slate-950/70 border border-slate-800 p-3 space-y-1">
                <p class="text-xs font-bold text-white">{{ a.title }}</p>
                <p class="text-xs text-slate-300">{{ a.message }}</p>
              </div>
            }
          </section>
        }
      </div>
      }
    }
  `,
})
export class MemberHomePageComponent implements OnInit {
  private readonly api = inject(ApiService);

  readonly navigate = output<'home' | 'attendance' | 'plans' | 'community' | 'support'>();
  readonly openHistory = output<MemberHistorySection>();
  readonly toast = output<{ message: string; type?: 'success' | 'error' }>();

  readonly FlameIcon = Flame;
  readonly AlertTriangleIcon = AlertTriangle;
  readonly ClockIcon = Clock;
  readonly UserCheckIcon = UserCheck;
  readonly LogOutIcon = LogOut;
  readonly CheckCircleIcon = CheckCircle2;
  readonly DumbbellIcon = Dumbbell;
  readonly UtensilsIcon = Utensils;
  readonly TargetIcon = Target;
  readonly PencilIcon = Pencil;
  readonly AwardIcon = Award;
  readonly ScaleIcon = Scale;
  readonly DropletsIcon = Droplets;
  readonly SparklesIcon = Sparkles;
  readonly MegaphoneIcon = Megaphone;

  readonly data = signal<MemberOverview | null>(null);
  readonly progressLogs = signal<ProgressLog[]>([]);
  readonly loading = signal(true);
  readonly busy = signal<string | null>(null);
  readonly editingGoal = signal(false);

  targetWorkouts = 5;
  goalNote = '';
  currentWeight = '';
  targetWeight = '';
  logWeight = '';
  logWater = '';
  logNotes = '';

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      const [ov, pr] = await Promise.all([
        this.api.getMemberOverview(),
        this.api.getMemberProgress(),
      ]);
      this.data.set(ov);
      this.progressLogs.set(pr.logs);
      this.targetWorkouts = ov.weeklyGoal.targetWorkouts;
      this.goalNote = ov.weeklyGoal.goalNote;
      this.currentWeight = ov.weeklyGoal.currentWeightKg !== null ? String(ov.weeklyGoal.currentWeightKg) : '';
      this.targetWeight = ov.weeklyGoal.targetWeightKg !== null ? String(ov.weeklyGoal.targetWeightKg) : '';
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to load dashboard', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  goalPct(): number {
    const d = this.data();
    if (!d) return 0;
    return Math.min(100, Math.round((d.weeklyGoal.completedWorkouts / Math.max(1, d.weeklyGoal.targetWorkouts)) * 100));
  }

  formatMinutes(mins: number | null): string {
    if (mins === null) return 'Active now';
    if (mins < 60) return `${mins}m`;
    const h = Math.floor(mins / 60);
    const m = mins % 60;
    return m > 0 ? `${h}h ${m}m` : `${h}h`;
  }

  async checkIn() {
    this.busy.set('checkin');
    try {
      const res = await this.api.memberCheckIn();
      this.toast.emit({ message: res.alreadyCheckedIn ? 'Already checked in today!' : `Checked in! ${res.greeting.title}` });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Check-in failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async checkOut() {
    this.busy.set('checkout');
    try {
      await this.api.memberCheckOut();
      this.toast.emit({ message: 'Workout completed and checked out! Great session!' });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Check-out failed', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async saveGoal() {
    this.busy.set('goal');
    try {
      await this.api.updateWeeklyGoal({
        weekly_workout_target: Number(this.targetWorkouts),
        weekly_goal_note: this.goalNote,
        current_weight_kg: this.currentWeight ? Number(this.currentWeight) : null,
        target_weight_kg: this.targetWeight ? Number(this.targetWeight) : null,
      });
      this.toast.emit({ message: 'Weekly goal updated!' });
      this.editingGoal.set(false);
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to update goal', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }

  async logProgress() {
    if (!this.logWeight && !this.logWater && !this.logNotes.trim()) return;
    this.busy.set('progress');
    try {
      await this.api.logMemberProgress({
        weight_kg: this.logWeight ? Number(this.logWeight) : null,
        water_liters: this.logWater ? Number(this.logWater) : null,
        notes: this.logNotes,
      });
      this.toast.emit({ message: 'Progress logged!' });
      this.logWeight = '';
      this.logWater = '';
      this.logNotes = '';
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to log progress', type: 'error' });
    } finally {
      this.busy.set(null);
    }
  }
}
