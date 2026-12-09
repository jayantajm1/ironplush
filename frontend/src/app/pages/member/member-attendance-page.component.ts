import { Component, OnChanges, OnInit, SimpleChanges, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  Calendar,
  CheckCircle2,
  Clock,
  Droplets,
  Dumbbell,
  Flame,
  Plus,
  Scale,
  Sparkles,
  Timer,
  Trash2,
  Utensils,
  X,
  LucideAngularModule,
} from 'lucide-angular';
import { ApiService } from '../../services/api.service';
import type {
  MemberAttendanceStats,
  MemberDietHistory,
  MemberWorkoutHistory,
  ProgressLog,
} from '../../models/gym.models';

export type MemberHistorySection = 'workout' | 'diet' | 'attendance';

@Component({
  selector: 'app-member-attendance-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule],
  template: `
    <div class="space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="text-xl font-extrabold text-white">My Fitness History</h1>
          <p class="text-xs text-slate-400">
            Track your workout sessions, diet &amp; macro intake, and gym attendance
          </p>
        </div>
        <div class="flex items-center gap-1 rounded-xl bg-slate-900 border border-slate-800 p-1">
          @for (dOpt of dayOptions; track dOpt) {
            <button
              type="button"
              (click)="setDays(dOpt)"
              [class]="days() === dOpt
                ? 'rounded-lg px-2.5 py-1.5 text-xs font-bold transition cursor-pointer bg-slate-800 text-emerald-300'
                : 'rounded-lg px-2.5 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-400 hover:text-white'"
            >
              {{ dOpt }}d
            </button>
          }
        </div>
      </div>

      <!-- Sub-Navigation -->
      <div class="grid grid-cols-3 gap-1.5 rounded-2xl bg-slate-900 border border-slate-800 p-1">
        <button
          type="button"
          (click)="section.set('workout')"
          [class]="section() === 'workout'
            ? 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 px-2 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
            : 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 px-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
        >
          <lucide-icon [img]="DumbbellIcon" class="w-3.5 h-3.5 shrink-0"></lucide-icon>
          <span class="truncate">Workouts</span>
        </button>
        <button
          type="button"
          (click)="section.set('diet')"
          [class]="section() === 'diet'
            ? 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 px-2 text-xs font-bold transition cursor-pointer bg-amber-500 text-slate-950'
            : 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 px-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
        >
          <lucide-icon [img]="UtensilsIcon" class="w-3.5 h-3.5 shrink-0"></lucide-icon>
          <span class="truncate">Diet</span>
        </button>
        <button
          type="button"
          (click)="section.set('attendance')"
          [class]="section() === 'attendance'
            ? 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 px-2 text-xs font-bold transition cursor-pointer bg-sky-500 text-slate-950'
            : 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 px-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
        >
          <lucide-icon [img]="CalendarIcon" class="w-3.5 h-3.5 shrink-0"></lucide-icon>
          <span class="truncate">Visits &amp; Body</span>
        </button>
      </div>

      @if (loading()) {
        <div class="py-8 text-center text-sm text-slate-400">Loading your history...</div>
      } @else if (section() === 'workout') {
        @if (workoutHistory(); as wh) {
          <div class="space-y-4">
            <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Days Trained</span>
                  <lucide-icon [img]="FlameIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-white">{{ wh.summary.totalDaysTrained }}</p>
                <p class="text-[10px] text-amber-300">{{ wh.summary.currentStreak }}d active streak</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Exercises</span>
                  <lucide-icon [img]="DumbbellIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-emerald-300">{{ wh.summary.totalExercisesCompleted }}</p>
                <p class="text-[10px] text-slate-400">{{ wh.summary.planCompletionsCount }} plan • {{ wh.summary.customLogsCount }} custom</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Workout Time</span>
                  <lucide-icon [img]="TimerIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-white">
                  {{ formatDuration(wh.summary.totalGymMinutes + wh.summary.totalCustomMinutes) }}
                </p>
                <p class="text-[10px] text-slate-400">Last {{ wh.summary.days }} days</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Burned</span>
                  <lucide-icon [img]="FlameIcon" class="w-4 h-4 text-rose-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-rose-300">{{ wh.summary.totalCaloriesBurned }}</p>
                <p class="text-[10px] text-slate-400">kcal from custom logs</p>
              </div>
            </div>

            <div class="flex items-center justify-between gap-2">
              <h2 class="text-sm font-bold text-white">Workout Log Timeline</h2>
              <button
                type="button"
                (click)="showWorkoutForm.set(!showWorkoutForm())"
                class="inline-flex items-center gap-1.5 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold px-3.5 py-2 text-xs transition cursor-pointer"
              >
                <lucide-icon [img]="showWorkoutForm() ? XIcon : PlusIcon" class="w-3.5 h-3.5"></lucide-icon>
                {{ showWorkoutForm() ? 'Close' : 'Log Workout' }}
              </button>
            </div>

            @if (showWorkoutForm()) {
              <form (ngSubmit)="submitWorkout()" class="rounded-2xl bg-slate-900 border border-emerald-500/40 p-4 space-y-3">
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Date *</label>
                    <input type="date" required [(ngModel)]="wDate" name="wDate" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div class="sm:col-span-2">
                    <label class="block text-[11px] text-slate-400 mb-1">Exercise / Activity *</label>
                    <input required [(ngModel)]="wName" name="wName" placeholder="e.g. Barbell Deadlift or Treadmill Run" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                </div>
                <div class="grid grid-cols-2 sm:grid-cols-4 gap-2.5">
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Category</label>
                    <select [(ngModel)]="wCategory" name="wCategory" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white">
                      <option value="strength">Strength</option>
                      <option value="cardio">Cardio</option>
                      <option value="hiit">HIIT</option>
                      <option value="mobility">Mobility</option>
                      <option value="other">Other</option>
                    </select>
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Sets / Reps</label>
                    <input [(ngModel)]="wSetsReps" name="wSetsReps" placeholder="e.g. 4 x 10" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Weight (kg)</label>
                    <input type="number" step="0.5" [(ngModel)]="wWeightKg" name="wWeightKg" placeholder="60" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Duration (min)</label>
                    <input type="number" min="1" [(ngModel)]="wDurationMin" name="wDurationMin" placeholder="30" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                </div>
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Calories Burned (kcal)</label>
                    <input type="number" min="0" [(ngModel)]="wCalories" name="wCalories" placeholder="220" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div class="sm:col-span-2">
                    <label class="block text-[11px] text-slate-400 mb-1">Notes</label>
                    <input [(ngModel)]="wNotes" name="wNotes" placeholder="Feeling strong, increased weight on final set..." class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                </div>
                <button type="submit" [disabled]="saving() === 'workout'" class="w-full sm:w-auto rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-5 py-2.5 text-xs cursor-pointer">
                  {{ saving() === 'workout' ? 'Saving...' : 'Save Workout Entry' }}
                </button>
              </form>
            }

            @if (wh.daysHistory.length === 0) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
                No workouts recorded in the last {{ wh.summary.days }} days. Check off exercises in Plans or tap Log Workout above!
              </div>
            } @else {
              <div class="space-y-3">
                @for (day of wh.daysHistory; track day.date) {
                  <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <div class="flex items-center gap-2">
                        <span class="font-mono text-sm font-bold text-white">{{ day.date }}</span>
                        @if (day.attendance) {
                          <span class="rounded-full bg-sky-500/15 border border-sky-500/30 px-2.5 py-0.5 text-[10px] font-semibold text-sky-300">
                            Gym {{ day.attendance.check_in_time.slice(11, 16) }}
                            {{ day.attendance.duration_minutes !== null ? '• ' + formatDuration(day.attendance.duration_minutes) : '' }}
                          </span>
                        }
                      </div>
                      <div class="flex items-center gap-2 text-xs">
                        <span class="rounded-lg bg-emerald-500/15 px-2.5 py-0.5 font-bold text-emerald-300">
                          {{ day.totalExercises }} exercise{{ day.totalExercises === 1 ? '' : 's' }}
                        </span>
                        @if (day.totalCaloriesBurned > 0) {
                          <span class="rounded-lg bg-rose-500/15 px-2.5 py-0.5 font-bold text-rose-300">
                            {{ day.totalCaloriesBurned }} kcal
                          </span>
                        }
                      </div>
                    </div>

                    @if (day.completedPlanItems.length > 0) {
                      <div class="space-y-1.5">
                        <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">Daily Plan Completed</p>
                        @for (ex of day.completedPlanItems; track ex.id) {
                          <div class="flex items-center justify-between gap-2 rounded-xl bg-slate-950/70 border border-slate-800/80 px-3 py-2 text-xs">
                            <div class="flex items-center gap-2 min-w-0">
                              <lucide-icon [img]="CheckCircleIcon" class="w-4 h-4 text-emerald-400 shrink-0"></lucide-icon>
                              <span class="font-semibold text-white truncate">{{ ex.exercise_name }}</span>
                            </div>
                            <span class="text-[11px] text-emerald-300 font-mono shrink-0">{{ ex.sets_reps }}</span>
                          </div>
                        }
                      </div>
                    }

                    @if (day.customLogs.length > 0) {
                      <div class="space-y-1.5">
                        <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">Logged Workouts</p>
                        @for (wl of day.customLogs; track wl.id) {
                          <div class="flex items-start justify-between gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 py-2.5 text-xs">
                            <div class="space-y-0.5 min-w-0">
                              <div class="flex flex-wrap items-center gap-2">
                                <span class="rounded-md bg-emerald-500/15 px-1.5 py-0.5 text-[10px] font-bold uppercase text-emerald-300">{{ wl.category }}</span>
                                <span class="font-bold text-white">{{ wl.exercise_name }}</span>
                                @if (wl.sets_reps) {
                                  <span class="text-slate-300 font-mono text-[11px]">{{ wl.sets_reps }}</span>
                                }
                                @if (wl.weight_kg !== null) {
                                  <span class="text-amber-300 font-semibold text-[11px]">{{ wl.weight_kg }} kg</span>
                                }
                                @if (wl.duration_minutes !== null) {
                                  <span class="text-sky-300 text-[11px]">{{ wl.duration_minutes }}m</span>
                                }
                                @if (wl.calories_burned !== null) {
                                  <span class="text-rose-300 text-[11px]">{{ wl.calories_burned }} kcal</span>
                                }
                              </div>
                              @if (wl.notes) {
                                <p class="text-[11px] text-slate-400">{{ wl.notes }}</p>
                              }
                            </div>
                            <button
                              type="button"
                              (click)="deleteWorkoutLog(wl.id)"
                              aria-label="Delete workout log"
                              class="p-1 rounded-lg text-slate-500 hover:text-rose-400 hover:bg-rose-500/10 shrink-0 cursor-pointer"
                            >
                              <lucide-icon [img]="Trash2Icon" class="w-3.5 h-3.5"></lucide-icon>
                            </button>
                          </div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            }
          </div>
        }
      } @else if (section() === 'diet') {
        @if (dietHistory(); as dh) {
          <div class="space-y-4">
            <div class="grid grid-cols-2 sm:grid-cols-4 gap-3">
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Days Tracked</span>
                  <lucide-icon [img]="CalendarIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-white">{{ dh.summary.totalDaysLogged }}</p>
                <p class="text-[10px] text-slate-400">{{ dh.summary.totalMealsLogged }} meals logged</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Avg Calories</span>
                  <lucide-icon [img]="FlameIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-amber-300">{{ dh.summary.avgDailyCalories }}</p>
                <p class="text-[10px] text-slate-400">Target {{ dh.summary.targetDailyCalories }} kcal/day</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Avg Protein</span>
                  <lucide-icon [img]="UtensilsIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-2xl font-extrabold text-emerald-300">{{ dh.summary.avgDailyProteinG }}g</p>
                <p class="text-[10px] text-slate-400">Target {{ dh.summary.targetDailyProteinG }}g/day</p>
              </div>
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5">
                <div class="flex items-center justify-between text-xs text-slate-400">
                  <span>Avg Carbs / Fat</span>
                  <lucide-icon [img]="DropletsIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
                </div>
                <p class="mt-1.5 text-lg font-extrabold text-sky-300">
                  {{ dh.summary.avgDailyCarbsG }}g / {{ dh.summary.avgDailyFatsG }}g
                </p>
                <p class="text-[10px] text-slate-400">
                  {{ dh.summary.avgWaterLiters !== null ? 'Water avg: ' + dh.summary.avgWaterLiters + 'L' : 'Log water on Home' }}
                </p>
              </div>
            </div>

            <div class="flex items-center justify-between gap-2">
              <h2 class="text-sm font-bold text-white">Diet &amp; Nutrition Timeline</h2>
              <button
                type="button"
                (click)="showDietForm.set(!showDietForm())"
                class="inline-flex items-center gap-1.5 rounded-xl bg-amber-500 hover:bg-amber-400 text-slate-950 font-bold px-3.5 py-2 text-xs transition cursor-pointer"
              >
                <lucide-icon [img]="showDietForm() ? XIcon : PlusIcon" class="w-3.5 h-3.5"></lucide-icon>
                {{ showDietForm() ? 'Close' : 'Log Meal / Food' }}
              </button>
            </div>

            @if (showDietForm()) {
              <form (ngSubmit)="submitDiet()" class="rounded-2xl bg-slate-900 border border-amber-500/40 p-4 space-y-3">
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Date *</label>
                    <input type="date" required [(ngModel)]="dDate" name="dDate" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Meal Slot</label>
                    <select [(ngModel)]="dSlot" name="dSlot" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white">
                      <option value="Breakfast">Breakfast</option>
                      <option value="Pre-Workout">Pre-Workout</option>
                      <option value="Lunch">Lunch</option>
                      <option value="Post-Workout">Post-Workout</option>
                      <option value="Dinner">Dinner</option>
                      <option value="Snack">Snack</option>
                    </select>
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Food / Meal Name *</label>
                    <input required [(ngModel)]="dFoodName" name="dFoodName" placeholder="e.g. Paneer Tikka Bowl" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                </div>
                <div class="grid grid-cols-2 sm:grid-cols-4 gap-2.5">
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Calories (kcal)</label>
                    <input type="number" min="0" required [(ngModel)]="dCalories" name="dCalories" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Protein (g)</label>
                    <input type="number" min="0" required [(ngModel)]="dProtein" name="dProtein" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Carbs (g)</label>
                    <input type="number" min="0" required [(ngModel)]="dCarbs" name="dCarbs" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                  <div>
                    <label class="block text-[11px] text-slate-400 mb-1">Fats (g)</label>
                    <input type="number" min="0" required [(ngModel)]="dFats" name="dFats" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  </div>
                </div>
                <div>
                  <label class="block text-[11px] text-slate-400 mb-1">Notes</label>
                  <input [(ngModel)]="dNotes" name="dNotes" placeholder="Portion size, hydration, or substitution notes..." class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                </div>
                <button type="submit" [disabled]="saving() === 'diet'" class="w-full sm:w-auto rounded-xl bg-amber-500 hover:bg-amber-400 disabled:opacity-50 text-slate-950 font-bold px-5 py-2.5 text-xs cursor-pointer">
                  {{ saving() === 'diet' ? 'Saving...' : 'Save Meal Entry' }}
                </button>
              </form>
            }

            @if (dh.daysHistory.length === 0) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
                No meals logged in the last {{ dh.summary.days }} days. Check off meals in Plans or tap Log Meal / Food above!
              </div>
            } @else {
              <div class="space-y-3">
                @for (day of dh.daysHistory; track day.date) {
                  <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
                    <div class="flex flex-wrap items-center justify-between gap-2">
                      <div class="flex items-center gap-2">
                        <span class="font-mono text-sm font-bold text-white">{{ day.date }}</span>
                        <span class="rounded-full bg-slate-800 px-2 py-0.5 text-[10px] text-slate-300">
                          {{ day.totalMealsCount }} meal{{ day.totalMealsCount === 1 ? '' : 's' }}
                        </span>
                        @if (day.waterLiters !== null) {
                          <span class="rounded-full bg-sky-500/15 px-2 py-0.5 text-[10px] font-semibold text-sky-300">
                            💧 {{ day.waterLiters }}L
                          </span>
                        }
                      </div>
                      <span class="text-xs font-extrabold text-amber-300">
                        {{ day.totalCalories }} / {{ day.targetCalories }} kcal
                      </span>
                    </div>

                    <div class="w-full h-2 rounded-full bg-slate-800 overflow-hidden">
                      <div
                        class="h-full rounded-full bg-gradient-to-r from-amber-500 to-emerald-400 transition-all"
                        [style.width.%]="caloriePct(day.totalCalories, day.targetCalories)"
                      ></div>
                    </div>

                    <div class="flex flex-wrap gap-2 text-[11px]">
                      <span class="rounded-lg bg-emerald-500/10 border border-emerald-500/20 px-2.5 py-1 text-emerald-300 font-semibold">
                        Protein: {{ day.totalProteinG }}g / {{ day.targetProteinG }}g
                      </span>
                      <span class="rounded-lg bg-sky-500/10 border border-sky-500/20 px-2.5 py-1 text-sky-300 font-semibold">
                        Carbs: {{ day.totalCarbsG }}g
                      </span>
                      <span class="rounded-lg bg-purple-500/10 border border-purple-500/20 px-2.5 py-1 text-purple-300 font-semibold">
                        Fats: {{ day.totalFatsG }}g
                      </span>
                    </div>

                    @if (day.completedPlanMeals.length > 0) {
                      <div class="space-y-1.5">
                        <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">Meal Plan Completed</p>
                        @for (m of day.completedPlanMeals; track m.id) {
                          <div class="flex flex-wrap items-center justify-between gap-2 rounded-xl bg-slate-950/70 border border-slate-800/80 px-3 py-2 text-xs">
                            <div class="flex items-center gap-2 min-w-0">
                              <lucide-icon [img]="CheckCircleIcon" class="w-4 h-4 text-emerald-400 shrink-0"></lucide-icon>
                              <span class="text-[10px] font-bold uppercase text-amber-300 shrink-0">{{ m.meal_slot }}</span>
                              <span class="font-semibold text-white truncate">{{ m.title }}</span>
                            </div>
                            <span class="text-[11px] text-slate-300 shrink-0">{{ m.calories }} kcal • {{ m.protein_g }}g P</span>
                          </div>
                        }
                      </div>
                    }

                    @if (day.customLogs.length > 0) {
                      <div class="space-y-1.5">
                        <p class="text-[10px] font-bold uppercase tracking-wider text-slate-400">Logged Foods</p>
                        @for (dl of day.customLogs; track dl.id) {
                          <div class="flex items-start justify-between gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 py-2.5 text-xs">
                            <div class="space-y-0.5 min-w-0">
                              <div class="flex flex-wrap items-center gap-2">
                                <span class="rounded-md bg-amber-500/15 px-1.5 py-0.5 text-[10px] font-bold uppercase text-amber-300">{{ dl.meal_slot }}</span>
                                <span class="font-bold text-white">{{ dl.food_name }}</span>
                                <span class="text-[11px] text-amber-300 font-semibold">{{ dl.calories }} kcal</span>
                                <span class="text-[11px] text-slate-400">P {{ dl.protein_g }}g • C {{ dl.carbs_g }}g • F {{ dl.fats_g }}g</span>
                              </div>
                              @if (dl.notes) {
                                <p class="text-[11px] text-slate-400">{{ dl.notes }}</p>
                              }
                            </div>
                            <button
                              type="button"
                              (click)="deleteDietLog(dl.id)"
                              aria-label="Delete diet log"
                              class="p-1 rounded-lg text-slate-500 hover:text-rose-400 hover:bg-rose-500/10 shrink-0 cursor-pointer"
                            >
                              <lucide-icon [img]="Trash2Icon" class="w-3.5 h-3.5"></lucide-icon>
                            </button>
                          </div>
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            }
          </div>
        }
      } @else {
        @if (attendanceData(); as d) {
        <div class="space-y-4">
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
                <span>Avg Visit</span>
                <lucide-icon [img]="TimerIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
              </div>
              <p class="mt-1.5 text-2xl font-extrabold text-white">
                {{ d.summary.avgWorkoutMinutes > 0 ? d.summary.avgWorkoutMinutes + 'm' : '--' }}
              </p>
              <p class="text-[10px] text-slate-400">Total: {{ formatDuration(d.summary.totalWorkoutMinutes) }}</p>
            </div>
          </div>

          @if (progressLogs().length > 0) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
              <h2 class="text-sm font-bold text-white flex items-center gap-2">
                <lucide-icon [img]="ScaleIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
                Body Weight, Water &amp; PR Logs
              </h2>
              <div class="space-y-1.5">
                @for (pl of progressLogs(); track pl.id) {
                  <div class="flex flex-wrap items-center justify-between gap-2 rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2 text-xs text-slate-200">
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
    </div>
  `,
})
export class MemberAttendancePageComponent implements OnInit, OnChanges {
  private readonly api = inject(ApiService);
  readonly initialSection = input<MemberHistorySection>('workout');
  readonly toast = output<{ message: string; type?: 'success' | 'error' }>();

  readonly FlameIcon = Flame;
  readonly CalendarIcon = Calendar;
  readonly TimerIcon = Timer;
  readonly ClockIcon = Clock;
  readonly SparklesIcon = Sparkles;
  readonly DumbbellIcon = Dumbbell;
  readonly UtensilsIcon = Utensils;
  readonly PlusIcon = Plus;
  readonly XIcon = X;
  readonly Trash2Icon = Trash2;
  readonly CheckCircleIcon = CheckCircle2;
  readonly DropletsIcon = Droplets;
  readonly ScaleIcon = Scale;

  readonly dayOptions = [7, 30, 90];
  readonly section = signal<MemberHistorySection>('workout');
  readonly days = signal(30);
  readonly loading = signal(true);
  readonly saving = signal<'workout' | 'diet' | null>(null);

  readonly attendanceData = signal<MemberAttendanceStats | null>(null);
  readonly workoutHistory = signal<MemberWorkoutHistory | null>(null);
  readonly dietHistory = signal<MemberDietHistory | null>(null);
  readonly progressLogs = signal<ProgressLog[]>([]);

  readonly showWorkoutForm = signal(false);
  readonly showDietForm = signal(false);

  private readonly todayStr = new Date().toISOString().slice(0, 10);

  wDate = this.todayStr;
  wName = '';
  wCategory = 'strength';
  wSetsReps = '';
  wWeightKg = '';
  wDurationMin = '';
  wCalories = '';
  wNotes = '';

  dDate = this.todayStr;
  dSlot = 'Lunch';
  dFoodName = '';
  dCalories = '400';
  dProtein = '25';
  dCarbs = '40';
  dFats = '12';
  dNotes = '';

  ngOnInit() {
    this.section.set(this.initialSection());
    void this.loadAll();
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['initialSection'] && !changes['initialSection'].firstChange) {
      this.section.set(this.initialSection());
    }
  }

  setDays(d: number) {
    this.days.set(d);
    void this.loadAll();
  }

  async loadAll() {
    try {
      const [att, wh, dh, pr] = await Promise.all([
        this.api.getMemberAttendance(),
        this.api.getMemberWorkoutHistory(this.days()),
        this.api.getMemberDietHistory(this.days()),
        this.api.getMemberProgress(),
      ]);
      this.attendanceData.set(att);
      this.workoutHistory.set(wh);
      this.dietHistory.set(dh);
      this.progressLogs.set(pr.logs);
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to load fitness history',
        type: 'error',
      });
    } finally {
      this.loading.set(false);
    }
  }

  async submitWorkout() {
    if (!this.wName.trim()) return;
    this.saving.set('workout');
    try {
      await this.api.logMemberWorkout({
        log_date: this.wDate,
        exercise_name: this.wName.trim(),
        category: this.wCategory,
        sets_reps: this.wSetsReps.trim(),
        weight_kg: this.wWeightKg ? Number(this.wWeightKg) : null,
        duration_minutes: this.wDurationMin ? Number(this.wDurationMin) : null,
        calories_burned: this.wCalories ? Number(this.wCalories) : null,
        notes: this.wNotes.trim(),
      });
      this.toast.emit({ message: 'Workout logged to your history!' });
      this.wName = '';
      this.wSetsReps = '';
      this.wWeightKg = '';
      this.wDurationMin = '';
      this.wCalories = '';
      this.wNotes = '';
      this.showWorkoutForm.set(false);
      await this.loadAll();
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to save workout',
        type: 'error',
      });
    } finally {
      this.saving.set(null);
    }
  }

  async deleteWorkoutLog(id: number) {
    try {
      await this.api.deleteMemberWorkoutLog(id);
      this.toast.emit({ message: 'Workout entry removed' });
      await this.loadAll();
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to delete entry',
        type: 'error',
      });
    }
  }

  async submitDiet() {
    if (!this.dFoodName.trim()) return;
    this.saving.set('diet');
    try {
      await this.api.logMemberDiet({
        log_date: this.dDate,
        meal_slot: this.dSlot,
        food_name: this.dFoodName.trim(),
        calories: Math.max(0, Number(this.dCalories) || 0),
        protein_g: Math.max(0, Number(this.dProtein) || 0),
        carbs_g: Math.max(0, Number(this.dCarbs) || 0),
        fats_g: Math.max(0, Number(this.dFats) || 0),
        notes: this.dNotes.trim(),
      });
      this.toast.emit({ message: 'Meal logged to your diet history!' });
      this.dFoodName = '';
      this.dNotes = '';
      this.showDietForm.set(false);
      await this.loadAll();
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to save meal',
        type: 'error',
      });
    } finally {
      this.saving.set(null);
    }
  }

  async deleteDietLog(id: number) {
    try {
      await this.api.deleteMemberDietLog(id);
      this.toast.emit({ message: 'Meal entry removed' });
      await this.loadAll();
    } catch (err) {
      this.toast.emit({
        message: err instanceof Error ? err.message : 'Failed to delete entry',
        type: 'error',
      });
    }
  }

  caloriePct(total: number, target: number): number {
    if (target <= 0) return total > 0 ? 100 : 0;
    return Math.min(100, Math.round((total / target) * 100));
  }

  formatDuration(mins: number | null): string {
    if (mins === null) return 'In Gym / Not Checked Out';
    if (mins === 0) return '0m';
    if (mins < 60) return `${mins}m`;
    const h = Math.floor(mins / 60);
    const m = mins % 60;
    return m > 0 ? `${h}h ${m}m` : `${h}h`;
  }
}
