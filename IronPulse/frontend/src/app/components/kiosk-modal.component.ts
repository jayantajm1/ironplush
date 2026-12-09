import { Component, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LucideAngularModule, QrCode, X, CheckCircle2, Flame, Sparkles, AlertTriangle } from 'lucide-angular';
import { PublicApiService } from '../services/public-api.service';
import type { CheckInResponse } from '../models/gym.models';

@Component({
  selector: 'app-kiosk-modal',
  standalone: true,
  imports: [FormsModule, LucideAngularModule],
  template: `
    @if (open()) {
      <div class="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-slate-950/80 backdrop-blur-sm p-0 sm:p-4">
        <div class="w-full sm:max-w-md rounded-t-3xl sm:rounded-2xl bg-slate-900 border border-slate-800 p-6 shadow-2xl">
          <div class="flex items-center justify-between mb-4">
            <div class="flex items-center gap-2.5">
              <div class="p-2 rounded-xl bg-emerald-500/15 text-emerald-400">
                <lucide-icon [img]="QrCodeIcon" class="w-5 h-5"></lucide-icon>
              </div>
              <div>
                <h2 class="text-lg font-bold text-white">Quick Member Check-In</h2>
                <p class="text-xs text-slate-400">Enter Member ID (e.g. GYM-1002) or Phone</p>
              </div>
            </div>
            <button
              type="button"
              (click)="closed.emit()"
              class="p-2 rounded-lg text-slate-400 hover:text-white hover:bg-slate-800"
              aria-label="Close check-in kiosk"
            >
              <lucide-icon [img]="XIcon" class="w-5 h-5"></lucide-icon>
            </button>
          </div>

          <form (ngSubmit)="submit()" class="space-y-3">
            <input
              type="text"
              [(ngModel)]="code"
              name="kioskCode"
              placeholder="Enter Member ID (GYM-1002) or Phone"
              class="w-full rounded-xl bg-slate-950 border border-slate-700 px-4 py-3 text-base text-white placeholder:text-slate-500 focus:outline-none focus:border-emerald-500"
            />
            <button
              type="submit"
              [disabled]="loading() || !code.trim()"
              class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold py-3 text-sm transition cursor-pointer"
            >
              {{ loading() ? 'Marking Attendance...' : 'Mark Daily Attendance' }}
            </button>
          </form>

          @if (error()) {
            <div class="mt-4 rounded-xl bg-rose-500/10 border border-rose-500/30 p-3 text-sm text-rose-300">
              {{ error() }}
            </div>
          }

          @if (result(); as res) {
            <div class="mt-5 rounded-2xl bg-gradient-to-br from-emerald-500/15 via-slate-800/70 to-slate-900 border border-emerald-500/30 p-4 space-y-3">
              <div class="flex items-center justify-between">
                <div class="flex items-center gap-2 text-emerald-300 font-semibold text-sm">
                  <lucide-icon [img]="CheckCircleIcon" class="w-4 h-4"></lucide-icon>
                  {{ res.alreadyCheckedIn ? 'Already Checked In Today' : 'Attendance Marked!' }}
                </div>
                <span class="inline-flex items-center gap-1 rounded-full bg-amber-500/20 px-2.5 py-0.5 text-xs font-bold text-amber-300">
                  <lucide-icon [img]="FlameIcon" class="w-3.5 h-3.5"></lucide-icon>
                  {{ res.member.current_streak }}d Streak
                </span>
              </div>

              <div>
                <p class="text-base font-bold text-white">{{ res.member.full_name }}</p>
                <p class="text-xs text-slate-400">
                  {{ res.member.member_code }} • {{ res.member.plan_name || 'Member' }}
                </p>
              </div>

              <div class="rounded-xl bg-slate-950/70 border border-slate-800 p-3">
                <div class="flex items-center gap-1.5 text-xs font-semibold text-emerald-400 mb-1">
                  <lucide-icon [img]="SparklesIcon" class="w-3.5 h-3.5"></lucide-icon>
                  {{ res.greeting.title }}
                </div>
                <p class="text-sm text-slate-200 leading-relaxed">{{ res.greeting.message }}</p>
              </div>

              @if (res.subscriptionWarning) {
                <div class="flex items-start gap-2 rounded-xl bg-amber-500/15 border border-amber-500/30 p-3 text-xs text-amber-200">
                  <lucide-icon [img]="AlertTriangleIcon" class="w-4 h-4 shrink-0 text-amber-400 mt-0.5"></lucide-icon>
                  <span>{{ res.subscriptionWarning }}</span>
                </div>
              }
            </div>
          }
        </div>
      </div>
    }
  `,
})
export class KioskModalComponent {
  private readonly publicApi = inject(PublicApiService);

  readonly open = input.required<boolean>();
  readonly closed = output<void>();
  readonly checkedIn = output<void>();

  readonly QrCodeIcon = QrCode;
  readonly XIcon = X;
  readonly CheckCircleIcon = CheckCircle2;
  readonly FlameIcon = Flame;
  readonly SparklesIcon = Sparkles;
  readonly AlertTriangleIcon = AlertTriangle;

  code = '';
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly result = signal<CheckInResponse | null>(null);

  async submit() {
    if (!this.code.trim()) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await this.publicApi.kioskCheckIn(this.code.trim());
      this.result.set(res);
      this.code = '';
      this.checkedIn.emit();
    } catch (err) {
      this.error.set(err instanceof Error ? err.message : 'Check-in failed');
    } finally {
      this.loading.set(false);
    }
  }
}
