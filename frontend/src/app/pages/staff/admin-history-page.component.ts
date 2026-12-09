import { Component, OnInit, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  Activity,
  ArrowLeft,
  Calendar,
  CheckCircle2,
  Droplets,
  Dumbbell,
  Flame,
  Scale,
  Search,
  Timer,
  Users,
  Utensils,
  LucideAngularModule,
} from 'lucide-angular';
import { ApiService } from '../../services/api.service';
import type {
  AdminAllUsersHistory,
  AdminMemberFullHistory,
  AdminUserHistorySummary,
} from '../../models/gym.models';
import { StatusBadgeComponent } from '../../components/status-badge.component';

@Component({
  selector: 'app-admin-history-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, StatusBadgeComponent],
  template: `
    <div class="space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="text-xl font-extrabold text-white">Member Diet &amp; Workout History</h1>
          <p class="text-xs text-slate-400">
            Track every member’s workouts, meals, macros, and gym check-ins
          </p>
        </div>
        <div class="flex items-center gap-1 rounded-xl bg-slate-900 border border-slate-800 p-1">
          @for (dOpt of dayOptions; track dOpt) {
            <button
              type="button"
              (click)="setDays(dOpt)"
              [class]="days() === dOpt
                ? 'rounded-lg px-2.5 py-1.5 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
                : 'rounded-lg px-2.5 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-400 hover:text-white'"
            >
              {{ dOpt }}d
            </button>
          }
        </div>
      </div>

      @if (selectedMember(); as sm) {
        <!-- Single Member Full History Drill-Down -->
        <div class="space-y-4">
          <div class="flex flex-wrap items-center justify-between gap-3 rounded-2xl bg-slate-900 border border-slate-800 p-4">
            <div class="flex items-center gap-3 min-w-0">
              <button
                type="button"
                (click)="clearSelectedMember()"
                class="inline-flex items-center gap-1.5 rounded-xl bg-slate-950 hover:bg-slate-800 border border-slate-800 px-3 py-2 text-xs font-semibold text-slate-200 cursor-pointer shrink-0"
              >
                <lucide-icon [img]="ArrowLeftIcon" class="w-3.5 h-3.5"></lucide-icon>
                All Members
              </button>
              <div class="min-w-0">
                <div class="flex items-center gap-2 flex-wrap">
                  <h2 class="text-base font-extrabold text-white truncate">{{ sm.member.full_name }}</h2>
                  <app-status-badge [status]="sm.member.computed_status" [daysRemaining]="sm.member.days_remaining"></app-status-badge>
                </div>
                <p class="text-xs text-slate-400">
                  {{ sm.member.member_code }} • Goal: {{ sm.member.goal }} • 🔥 {{ sm.member.current_streak }}d streak
                </p>
              </div>
            </div>
            <div class="grid grid-cols-2 gap-1 rounded-xl bg-slate-950 border border-slate-800 p-1">
              <button
                type="button"
                (click)="detailTab.set('workout')"
                [class]="detailTab() === 'workout'
                  ? 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-bold cursor-pointer bg-emerald-500 text-slate-950'
                  : 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-bold cursor-pointer text-slate-300'"
              >
                <lucide-icon [img]="DumbbellIcon" class="w-3.5 h-3.5"></lucide-icon>
                Workouts ({{ sm.workoutHistory.summary.totalExercisesCompleted }})
              </button>
              <button
                type="button"
                (click)="detailTab.set('diet')"
                [class]="detailTab() === 'diet'
                  ? 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-bold cursor-pointer bg-amber-500 text-slate-950'
                  : 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-bold cursor-pointer text-slate-300'"
              >
                <lucide-icon [img]="UtensilsIcon" class="w-3.5 h-3.5"></lucide-icon>
                Diet ({{ sm.dietHistory.summary.totalMealsLogged }})
              </button>
            </div>
          </div>

          @if (detailTab() === 'workout') {
            <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Days Trained</span>
                <p class="mt-1 text-2xl font-extrabold text-white">{{ sm.workoutHistory.summary.totalDaysTrained }}</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Exercises Done</span>
                <p class="mt-1 text-2xl font-extrabold text-emerald-300">{{ sm.workoutHistory.summary.totalExercisesCompleted }}</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Total Duration</span>
                <p class="mt-1 text-2xl font-extrabold text-sky-300">
                  {{ formatDuration(sm.workoutHistory.summary.totalGymMinutes + sm.workoutHistory.summary.totalCustomMinutes) }}
                </p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Calories Burned</span>
                <p class="mt-1 text-2xl font-extrabold text-rose-300">{{ sm.workoutHistory.summary.totalCaloriesBurned }}</p>
              </div>
            </div>

            @if (sm.workoutHistory.daysHistory.length === 0) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
                No workout history recorded for {{ sm.member.full_name }} in the last {{ days() }} days.
              </div>
            } @else {
              <div class="space-y-3">
                @for (day of sm.workoutHistory.daysHistory; track day.date) {
                  <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <div class="flex items-center gap-2">
                        <span class="font-mono text-sm font-bold text-white">{{ day.date }}</span>
                        @if (day.attendance) {
                          <span class="rounded-full bg-sky-500/15 px-2.5 py-0.5 text-[10px] font-semibold text-sky-300">
                            Check-In {{ day.attendance.check_in_time.slice(11, 16) }}
                            {{ day.attendance.duration_minutes !== null ? '• ' + formatDuration(day.attendance.duration_minutes) : '' }}
                          </span>
                        }
                      </div>
                      <span class="text-xs font-bold text-emerald-300">{{ day.totalExercises }} exercises</span>
                    </div>
                    @for (ex of day.completedPlanItems; track ex.id) {
                      <div class="flex items-center justify-between rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2 text-xs">
                        <span class="flex items-center gap-2 text-white font-medium">
                          <lucide-icon [img]="CheckCircleIcon" class="w-3.5 h-3.5 text-emerald-400"></lucide-icon>
                          {{ ex.exercise_name }}
                        </span>
                        <span class="text-emerald-300 font-mono text-[11px]">{{ ex.sets_reps }}</span>
                      </div>
                    }
                    @for (wl of day.customLogs; track wl.id) {
                      <div class="rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs space-y-0.5">
                        <div class="flex flex-wrap items-center gap-2">
                          <span class="rounded bg-emerald-500/15 px-1.5 py-0.5 text-[10px] font-bold uppercase text-emerald-300">{{ wl.category }}</span>
                          <span class="font-bold text-white">{{ wl.exercise_name }}</span>
                          @if (wl.sets_reps) {
                            <span class="text-slate-300 font-mono text-[11px]">{{ wl.sets_reps }}</span>
                          }
                          @if (wl.weight_kg !== null) {
                            <span class="text-amber-300 text-[11px]">{{ wl.weight_kg }} kg</span>
                          }
                          @if (wl.duration_minutes !== null) {
                            <span class="text-sky-300 text-[11px]">{{ wl.duration_minutes }}m</span>
                          }
                        </div>
                        @if (wl.notes) {
                          <p class="text-[11px] text-slate-400">{{ wl.notes }}</p>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            }
          } @else {
            <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Days Logged</span>
                <p class="mt-1 text-2xl font-extrabold text-white">{{ sm.dietHistory.summary.totalDaysLogged }}</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Avg Calories</span>
                <p class="mt-1 text-2xl font-extrabold text-amber-300">{{ sm.dietHistory.summary.avgDailyCalories }}</p>
                <p class="text-[10px] text-slate-400">Target {{ sm.dietHistory.summary.targetDailyCalories }} kcal</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Avg Protein</span>
                <p class="mt-1 text-2xl font-extrabold text-emerald-300">{{ sm.dietHistory.summary.avgDailyProteinG }}g</p>
                <p class="text-[10px] text-slate-400">Target {{ sm.dietHistory.summary.targetDailyProteinG }}g</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <span class="text-xs text-slate-400">Carbs / Fats</span>
                <p class="mt-1 text-lg font-extrabold text-sky-300">
                  {{ sm.dietHistory.summary.avgDailyCarbsG }}g / {{ sm.dietHistory.summary.avgDailyFatsG }}g
                </p>
              </div>
            </div>

            @if (sm.dietHistory.daysHistory.length === 0) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
                No diet history recorded for {{ sm.member.full_name }} in the last {{ days() }} days.
              </div>
            } @else {
              <div class="space-y-3">
                @for (day of sm.dietHistory.daysHistory; track day.date) {
                  <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <div class="flex items-center gap-2">
                        <span class="font-mono text-sm font-bold text-white">{{ day.date }}</span>
                        @if (day.waterLiters !== null) {
                          <span class="rounded-full bg-sky-500/15 px-2 py-0.5 text-[10px] text-sky-300">💧 {{ day.waterLiters }}L</span>
                        }
                      </div>
                      <span class="text-xs font-extrabold text-amber-300">
                        {{ day.totalCalories }} / {{ day.targetCalories }} kcal • P {{ day.totalProteinG }}g
                      </span>
                    </div>
                    @for (m of day.completedPlanMeals; track m.id) {
                      <div class="flex items-center justify-between rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2 text-xs">
                        <span class="flex items-center gap-2 text-white">
                          <lucide-icon [img]="CheckCircleIcon" class="w-3.5 h-3.5 text-emerald-400"></lucide-icon>
                          <span class="text-[10px] font-bold uppercase text-amber-300">{{ m.meal_slot }}</span>
                          {{ m.title }}
                        </span>
                        <span class="text-slate-300 text-[11px]">{{ m.calories }} kcal • {{ m.protein_g }}g P</span>
                      </div>
                    }
                    @for (dl of day.customLogs; track dl.id) {
                      <div class="rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs space-y-0.5">
                        <div class="flex flex-wrap items-center justify-between gap-2">
                          <span class="font-bold text-white">
                            <span class="text-[10px] uppercase text-amber-300 mr-1.5">{{ dl.meal_slot }}</span>
                            {{ dl.food_name }}
                          </span>
                          <span class="text-[11px] text-amber-300">
                            {{ dl.calories }} kcal • P {{ dl.protein_g }}g • C {{ dl.carbs_g }}g • F {{ dl.fats_g }}g
                          </span>
                        </div>
                        @if (dl.notes) {
                          <p class="text-[11px] text-slate-400">{{ dl.notes }}</p>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            }
          }

          @if (sm.progressLogs.length > 0) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2">
              <h3 class="text-xs font-bold uppercase tracking-wider text-purple-300 flex items-center gap-1.5">
                <lucide-icon [img]="ScaleIcon" class="w-3.5 h-3.5"></lucide-icon>
                Body Weight, Water &amp; PR Logs
              </h3>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-2">
                @for (pl of sm.progressLogs.slice(0, 6); track pl.id) {
                  <div class="flex items-center justify-between rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-slate-200">
                    <span>
                      {{ pl.weight_kg ? pl.weight_kg + ' kg ' : '' }}
                      {{ pl.water_liters ? '💧 ' + pl.water_liters + 'L ' : '' }}
                      {{ pl.notes }}
                    </span>
                    <span class="font-mono text-[11px] text-slate-500">{{ pl.log_date }}</span>
                  </div>
                }
              </div>
            </div>
          }
        </div>
      } @else {
        <!-- All Users History Overview & Feed -->
        @if (loading() && !data()) {
          <div class="py-8 text-center text-sm text-slate-400">Loading all member histories...</div>
        } @else {
          @if (data(); as d) {
          <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
              <div class="flex items-center justify-between text-xs text-slate-400">
                <span>Members Tracked</span>
                <lucide-icon [img]="UsersIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
              </div>
              <p class="mt-1.5 text-2xl font-extrabold text-white">{{ d.summary.totalMembersTracked }}</p>
              <p class="text-[10px] text-slate-400">of {{ d.memberSummaries.length }} members</p>
            </div>
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
              <div class="flex items-center justify-between text-xs text-slate-400">
                <span>Workouts Logged</span>
                <lucide-icon [img]="DumbbellIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
              </div>
              <p class="mt-1.5 text-2xl font-extrabold text-emerald-300">{{ d.summary.totalWorkoutsLogged }}</p>
              <p class="text-[10px] text-slate-400">Last {{ d.summary.days }} days</p>
            </div>
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
              <div class="flex items-center justify-between text-xs text-slate-400">
                <span>Meals Logged</span>
                <lucide-icon [img]="UtensilsIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
              </div>
              <p class="mt-1.5 text-2xl font-extrabold text-amber-300">{{ d.summary.totalMealsLogged }}</p>
              <p class="text-[10px] text-slate-400">Plan + custom diet logs</p>
            </div>
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
              <div class="flex items-center justify-between text-xs text-slate-400">
                <span>Gym Visits</span>
                <lucide-icon [img]="CalendarIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
              </div>
              <p class="mt-1.5 text-2xl font-extrabold text-sky-300">{{ d.summary.totalCheckIns }}</p>
              <p class="text-[10px] text-slate-400">Attendance check-ins</p>
            </div>
          </div>

          <div class="flex flex-col sm:flex-row gap-3">
            <div class="flex items-center gap-2.5 flex-1 rounded-xl bg-slate-900 border border-slate-800 px-3.5 focus-within:border-emerald-500">
              <lucide-icon [img]="SearchIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
              <input
                type="text"
                [ngModel]="search()"
                (ngModelChange)="onSearchChange($event)"
                placeholder="Filter by member name, phone, or code..."
                class="flex-1 min-w-0 bg-transparent py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none"
              />
            </div>

            <div class="flex items-center gap-1 rounded-xl bg-slate-900 border border-slate-800 p-1">
              <button
                type="button"
                (click)="viewMode.set('members')"
                [class]="viewMode() === 'members'
                  ? 'rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
                  : 'rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
              >
                By Member
              </button>
              <button
                type="button"
                (click)="viewMode.set('feed')"
                [class]="viewMode() === 'feed'
                  ? 'rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
                  : 'rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
              >
                All Activity Feed ({{ d.activityFeed.length }})
              </button>
            </div>
          </div>

          @if (viewMode() === 'members') {
            @if (d.memberSummaries.length === 0) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
                No matching members found.
              </div>
            } @else {
              <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-3">
                @for (ms of d.memberSummaries; track ms.member_id) {
                  <button
                    type="button"
                    (click)="inspectMember(ms)"
                    class="rounded-2xl bg-slate-900 hover:bg-slate-900/70 border border-slate-800 hover:border-emerald-500/40 p-4 text-left space-y-3 transition cursor-pointer"
                  >
                    <div class="flex items-start justify-between gap-2">
                      <div class="min-w-0">
                        <h3 class="font-bold text-sm text-white truncate">{{ ms.full_name }}</h3>
                        <p class="text-xs text-slate-400">{{ ms.member_code }} • {{ ms.goal }}</p>
                      </div>
                      <app-status-badge [status]="ms.computed_status"></app-status-badge>
                    </div>

                    <div class="grid grid-cols-4 gap-1.5 rounded-xl bg-slate-950/70 border border-slate-800/80 p-2.5 text-center">
                      <div>
                        <span class="text-[10px] text-slate-500 block">Workouts</span>
                        <span class="text-xs font-extrabold text-emerald-300">{{ ms.workouts_completed }}</span>
                      </div>
                      <div>
                        <span class="text-[10px] text-slate-500 block">Meals</span>
                        <span class="text-xs font-extrabold text-amber-300">{{ ms.meals_logged }}</span>
                      </div>
                      <div>
                        <span class="text-[10px] text-slate-500 block">Avg kcal</span>
                        <span class="text-xs font-extrabold text-white">{{ ms.avg_daily_calories || '--' }}</span>
                      </div>
                      <div>
                        <span class="text-[10px] text-slate-500 block">Visits</span>
                        <span class="text-xs font-extrabold text-sky-300">{{ ms.checkins_count }}</span>
                      </div>
                    </div>

                    <div class="flex items-center justify-between text-[11px]">
                      <span class="text-slate-400">
                        {{ ms.last_active_date ? 'Last active: ' + ms.last_active_date : 'No recent logs' }}
                      </span>
                      <span class="font-semibold text-emerald-400">Inspect History →</span>
                    </div>
                  </button>
                }
              </div>
            }
          } @else {
            <div class="space-y-3">
              <div class="flex flex-wrap items-center gap-1.5">
                @for (t of typeFilters; track t.id) {
                  <button
                    type="button"
                    (click)="setFeedType(t.id)"
                    [class]="feedType() === t.id
                      ? 'rounded-xl px-3.5 py-2 text-xs font-semibold cursor-pointer bg-emerald-500 text-slate-950'
                      : 'rounded-xl px-3.5 py-2 text-xs font-semibold cursor-pointer bg-slate-900 text-slate-300 border border-slate-800 hover:bg-slate-800'"
                  >
                    {{ t.label }}
                  </button>
                }
              </div>

              @if (d.activityFeed.length === 0) {
                <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
                  No activity recorded for this filter.
                </div>
              } @else {
                <div class="space-y-2.5">
                  @for (item of d.activityFeed; track item.id) {
                    <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5 flex flex-col sm:flex-row sm:items-center justify-between gap-2">
                      <div class="space-y-1 min-w-0">
                        <div class="flex flex-wrap items-center gap-2">
                          <span
                            [class]="item.activity_type === 'workout'
                              ? 'rounded-md bg-emerald-500/15 px-2 py-0.5 text-[10px] font-bold uppercase text-emerald-300'
                              : item.activity_type === 'diet'
                                ? 'rounded-md bg-amber-500/15 px-2 py-0.5 text-[10px] font-bold uppercase text-amber-300'
                                : 'rounded-md bg-sky-500/15 px-2 py-0.5 text-[10px] font-bold uppercase text-sky-300'"
                          >
                            {{ item.activity_type }}
                          </span>
                          <button
                            type="button"
                            (click)="inspectMemberById(item.member_id)"
                            class="text-xs font-bold text-white hover:text-emerald-300 cursor-pointer"
                          >
                            {{ item.full_name }} ({{ item.member_code }})
                          </button>
                          <span class="text-[11px] font-mono text-slate-500">{{ item.date }}</span>
                        </div>
                        <p class="text-xs font-semibold text-slate-100">{{ item.title }}</p>
                        @if (item.subtitle) {
                          <p class="text-[11px] text-slate-400">{{ item.subtitle }}</p>
                        }
                      </div>
                      <div class="flex flex-wrap items-center gap-1.5 shrink-0 text-[11px]">
                        @if (item.calories !== null) {
                          <span class="rounded-lg bg-amber-500/15 px-2 py-1 font-semibold text-amber-300">
                            {{ item.calories }} kcal
                          </span>
                        }
                        @if (item.protein_g !== null) {
                          <span class="rounded-lg bg-emerald-500/15 px-2 py-1 font-semibold text-emerald-300">
                            {{ item.protein_g }}g P
                          </span>
                        }
                        @if (item.duration_minutes !== null) {
                          <span class="rounded-lg bg-sky-500/15 px-2 py-1 font-semibold text-sky-300">
                            {{ formatDuration(item.duration_minutes) }}
                          </span>
                        }
                      </div>
                    </div>
                  }
                </div>
              }
            </div>
          }
          }
        }
      }
    </div>
  `,
})
export class AdminHistoryPageComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly toast = output<{ message: string; type?: 'success' | 'error' }>();

  readonly UsersIcon = Users;
  readonly DumbbellIcon = Dumbbell;
  readonly UtensilsIcon = Utensils;
  readonly CalendarIcon = Calendar;
  readonly SearchIcon = Search;
  readonly ArrowLeftIcon = ArrowLeft;
  readonly CheckCircleIcon = CheckCircle2;
  readonly FlameIcon = Flame;
  readonly TimerIcon = Timer;
  readonly DropletsIcon = Droplets;
  readonly ScaleIcon = Scale;
  readonly ActivityIcon = Activity;

  readonly dayOptions = [7, 30, 90];
  readonly typeFilters: Array<{ id: 'all' | 'workout' | 'diet' | 'attendance'; label: string }> = [
    { id: 'all', label: 'All Activity' },
    { id: 'workout', label: 'Workouts' },
    { id: 'diet', label: 'Diet & Meals' },
    { id: 'attendance', label: 'Gym Visits' },
  ];

  readonly days = signal(30);
  readonly search = signal('');
  readonly feedType = signal<'all' | 'workout' | 'diet' | 'attendance'>('all');
  readonly viewMode = signal<'members' | 'feed'>('members');
  readonly loading = signal(true);
  readonly data = signal<AdminAllUsersHistory | null>(null);
  readonly selectedMember = signal<AdminMemberFullHistory | null>(null);
  readonly detailTab = signal<'workout' | 'diet'>('workout');

  ngOnInit() {
    void this.loadAll();
  }

  setDays(d: number) {
    this.days.set(d);
    const sm = this.selectedMember();
    if (sm) {
      void this.inspectMemberById(sm.member.id);
    } else {
      void this.loadAll();
    }
  }

  onSearchChange(val: string) {
    this.search.set(val);
    void this.loadAll();
  }

  setFeedType(t: 'all' | 'workout' | 'diet' | 'attendance') {
    this.feedType.set(t);
    void this.loadAll();
  }

  async loadAll() {
    try {
      this.data.set(
        await this.api.getAdminAllUsersHistory({
          days: this.days(),
          type: this.feedType(),
          search: this.search().trim() || undefined,
        })
      );
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to load user history',
        type: 'error',
      });
    } finally {
      this.loading.set(false);
    }
  }

  inspectMember(ms: AdminUserHistorySummary) {
    void this.inspectMemberById(ms.member_id);
  }

  async inspectMemberById(memberId: number) {
    try {
      this.selectedMember.set(await this.api.getAdminMemberHistory(memberId, this.days()));
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to load member history',
        type: 'error',
      });
    }
  }

  clearSelectedMember() {
    this.selectedMember.set(null);
    void this.loadAll();
  }

  formatDuration(mins: number | null): string {
    if (mins === null) return 'Active';
    if (mins === 0) return '0m';
    if (mins < 60) return `${mins}m`;
    const h = Math.floor(mins / 60);
    const m = mins % 60;
    return m > 0 ? `${h}h ${m}m` : `${h}h`;
  }
}
