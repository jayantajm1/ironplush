import { Component, OnInit, inject, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CheckCircle2, Circle, Dumbbell, Flame, History, Timer, Utensils, LucideAngularModule } from 'lucide-angular';
import { ApiService } from '../../services/api.service';
import type { MemberPlansData } from '../../models/gym.models';
import type { MemberHistorySection } from './member-attendance-page.component';

@Component({
  selector: 'app-member-plans-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule],
  template: `
    @if (loading() && !data()) {
      <div class="py-8 text-center text-sm text-slate-400">Loading your daily plans...</div>
    } @else {
      @if (data(); as d) {
      <div class="space-y-4">
        <div class="flex flex-wrap items-center justify-between gap-3">
          <div>
            <h1 class="text-xl font-extrabold text-white">Daily Workout &amp; Meal Plan</h1>
            <p class="text-xs text-slate-400">
              Tap any exercise or meal to check it off ({{ d.date }})
            </p>
          </div>
          <div class="flex flex-wrap items-center gap-2">
            <input
              type="date"
              [ngModel]="selectedDate()"
              (ngModelChange)="onDateChange($event)"
              aria-label="Plan date"
              class="rounded-xl bg-slate-900 border border-slate-800 px-3 py-1.5 text-xs text-white"
            />
            <div class="flex items-center gap-1 rounded-xl bg-slate-900 border border-slate-800 p-1">
              <button
                type="button"
                (click)="view.set('workout')"
                [class]="view() === 'workout'
                  ? 'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
                  : 'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
              >
                <lucide-icon [img]="DumbbellIcon" class="w-3.5 h-3.5"></lucide-icon>
                Workout ({{ workoutDone() }}/{{ d.workoutItems.length }})
              </button>
              <button
                type="button"
                (click)="view.set('meal')"
                [class]="view() === 'meal'
                  ? 'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer bg-amber-500 text-slate-950'
                  : 'inline-flex items-center gap-1.5 rounded-lg px-3.5 py-2 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
              >
                <lucide-icon [img]="UtensilsIcon" class="w-3.5 h-3.5"></lucide-icon>
                Meals ({{ mealDone() }}/{{ d.mealItems.length }})
              </button>
            </div>
          </div>
        </div>

        @if (view() === 'workout') {
          <div class="space-y-3">
            <div class="rounded-2xl bg-gradient-to-r from-emerald-500/15 to-slate-900 border border-emerald-500/30 p-4 flex flex-wrap items-center justify-between gap-2">
              <div>
                <p class="text-[11px] uppercase font-bold text-emerald-300">Focus ({{ d.date }})</p>
                <h2 class="text-base font-extrabold text-white">{{ d.focusTitle }}</h2>
              </div>
              <div class="flex flex-wrap items-center gap-2">
                <button
                  type="button"
                  (click)="openHistory.emit('workout')"
                  class="inline-flex items-center gap-1 rounded-xl bg-slate-950/80 hover:bg-slate-800 border border-slate-700 px-3 py-1.5 text-xs font-semibold text-emerald-300 cursor-pointer"
                >
                  <lucide-icon [img]="HistoryIcon" class="w-3.5 h-3.5"></lucide-icon>
                  Workout History →
                </button>
                <span class="rounded-xl bg-slate-950/80 px-3 py-1.5 text-xs font-bold text-emerald-300">
                  {{ workoutDone() }}/{{ d.workoutItems.length }} Done
                </span>
                @if (workoutDone() < d.workoutItems.length) {
                  <button
                    type="button"
                    (click)="markAllWorkouts()"
                    class="rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold px-3 py-1.5 text-xs cursor-pointer"
                  >
                    Mark All Done
                  </button>
                }
              </div>
            </div>

            @for (item of d.workoutItems; track item.id) {
              <button
                type="button"
                (click)="toggleWorkout(item.id)"
                [class]="item.completed_today
                  ? 'w-full text-left rounded-2xl border p-4 flex items-start gap-3 transition cursor-pointer bg-emerald-950/25 border-emerald-500/40'
                  : 'w-full text-left rounded-2xl border p-4 flex items-start gap-3 transition cursor-pointer bg-slate-900 border-slate-800 hover:border-slate-700'"
              >
                <div class="pt-0.5 shrink-0">
                  <lucide-icon [img]="item.completed_today ? CheckCircleIcon : CircleIcon" [class]="item.completed_today ? 'w-5 h-5 text-emerald-400' : 'w-5 h-5 text-slate-500'"></lucide-icon>
                </div>
                <div class="flex-1 min-w-0 space-y-1">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <span [class]="item.completed_today ? 'font-bold text-sm line-through text-slate-400' : 'font-bold text-sm text-white'">
                      {{ item.exercise_name }}
                    </span>
                    <span class="rounded-lg bg-slate-950 border border-slate-800 px-2.5 py-0.5 text-xs font-semibold text-emerald-300">
                      {{ item.sets_reps }}
                    </span>
                  </div>
                  @if (item.notes) {
                    <p class="text-xs text-slate-400">{{ item.notes }}</p>
                  }
                  <p class="text-[11px] text-slate-500 inline-flex items-center gap-1">
                    <lucide-icon [img]="TimerIcon" class="w-3 h-3"></lucide-icon> Rest: {{ item.rest_seconds }}s
                  </p>
                </div>
              </button>
            }
          </div>
        } @else {
          <div class="space-y-3">
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-3.5 space-y-2.5">
              <div class="grid grid-cols-4 gap-2 text-center">
                <div>
                  <span class="text-[10px] text-slate-400 block">Calories</span>
                  <span class="text-sm font-extrabold text-amber-300 flex items-center justify-center gap-1">
                    <lucide-icon [img]="FlameIcon" class="w-3.5 h-3.5"></lucide-icon>
                    {{ d.macroTotals.calories }}
                  </span>
                </div>
                <div>
                  <span class="text-[10px] text-slate-400 block">Protein</span>
                  <span class="text-sm font-extrabold text-emerald-300">{{ d.macroTotals.protein_g }}g</span>
                </div>
                <div>
                  <span class="text-[10px] text-slate-400 block">Carbs</span>
                  <span class="text-sm font-extrabold text-sky-300">{{ d.macroTotals.carbs_g }}g</span>
                </div>
                <div>
                  <span class="text-[10px] text-slate-400 block">Fats</span>
                  <span class="text-sm font-extrabold text-purple-300">{{ d.macroTotals.fats_g }}g</span>
                </div>
              </div>
              <div class="flex justify-end pt-1 border-t border-slate-800/80">
                <button
                  type="button"
                  (click)="openHistory.emit('diet')"
                  class="inline-flex items-center gap-1 text-xs font-semibold text-amber-300 hover:text-amber-200 cursor-pointer"
                >
                  <lucide-icon [img]="HistoryIcon" class="w-3.5 h-3.5"></lucide-icon>
                  View Diet History &amp; Log Custom Meal →
                </button>
              </div>
            </div>

            @for (meal of d.mealItems; track meal.id) {
              <button
                type="button"
                (click)="toggleMeal(meal.id)"
                [class]="meal.completed_today
                  ? 'w-full text-left rounded-2xl border p-4 flex items-start gap-3 transition cursor-pointer bg-emerald-950/25 border-emerald-500/40'
                  : 'w-full text-left rounded-2xl border p-4 flex items-start gap-3 transition cursor-pointer bg-slate-900 border-slate-800 hover:border-slate-700'"
              >
                <div class="pt-0.5 shrink-0">
                  <lucide-icon [img]="meal.completed_today ? CheckCircleIcon : CircleIcon" [class]="meal.completed_today ? 'w-5 h-5 text-emerald-400' : 'w-5 h-5 text-slate-500'"></lucide-icon>
                </div>
                <div class="flex-1 space-y-1">
                  <div class="flex flex-wrap items-center justify-between gap-2">
                    <span class="text-[11px] font-bold uppercase tracking-wider text-amber-300">{{ meal.meal_slot }}</span>
                    <span class="text-[11px] font-semibold text-slate-300">{{ meal.calories }} kcal • {{ meal.protein_g }}g protein</span>
                  </div>
                  <p [class]="meal.completed_today ? 'text-sm font-bold line-through text-slate-400' : 'text-sm font-bold text-white'">
                    {{ meal.title }}
                  </p>
                  <p class="text-xs text-slate-300 leading-relaxed">{{ meal.items_description }}</p>
                </div>
              </button>
            }
          </div>
        }
      </div>
      }
    }
  `,
})
export class MemberPlansPageComponent implements OnInit {
  private readonly api = inject(ApiService);
  readonly openHistory = output<MemberHistorySection>();
  readonly toast = output<{ message: string; type?: 'success' | 'error' }>();

  readonly DumbbellIcon = Dumbbell;
  readonly UtensilsIcon = Utensils;
  readonly CheckCircleIcon = CheckCircle2;
  readonly CircleIcon = Circle;
  readonly TimerIcon = Timer;
  readonly FlameIcon = Flame;
  readonly HistoryIcon = History;

  readonly data = signal<MemberPlansData | null>(null);
  readonly view = signal<'workout' | 'meal'>('workout');
  readonly selectedDate = signal(new Date().toISOString().slice(0, 10));
  readonly loading = signal(true);

  ngOnInit() {
    void this.load();
  }

  onDateChange(dateStr: string) {
    if (!dateStr) return;
    this.selectedDate.set(dateStr);
    void this.load();
  }

  async load() {
    try {
      this.data.set(await this.api.getMemberPlans(this.selectedDate()));
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to load plans', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  workoutDone(): number {
    return this.data()?.workoutItems.filter((w) => w.completed_today).length ?? 0;
  }

  mealDone(): number {
    return this.data()?.mealItems.filter((m) => m.completed_today).length ?? 0;
  }

  async toggleWorkout(id: number) {
    try {
      const res = await this.api.toggleWorkoutItem(id, this.selectedDate());
      this.toast.emit({ message: res.completed ? 'Exercise marked complete!' : 'Exercise unchecked' });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to update', type: 'error' });
    }
  }

  async markAllWorkouts() {
    const remaining = this.data()?.workoutItems.filter((w) => !w.completed_today) ?? [];
    await Promise.all(remaining.map((w) => this.api.toggleWorkoutItem(w.id, this.selectedDate())));
    this.toast.emit({ message: 'All exercises marked complete!' });
    await this.load();
  }

  async toggleMeal(id: number) {
    try {
      const res = await this.api.toggleMealItem(id, this.selectedDate());
      this.toast.emit({ message: res.completed ? 'Meal logged!' : 'Meal unchecked' });
      await this.load();
    } catch (err) {
      this.toast.emit({ message: err instanceof Error ? err.message : 'Failed to update', type: 'error' });
    }
  }
}
