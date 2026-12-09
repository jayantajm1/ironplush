import { Component, OnInit, inject, signal } from '@angular/core';
import { Activity, Database, RefreshCw, Server, LucideAngularModule } from 'lucide-angular';
import { PublicApiService } from '../services/public-api.service';
import type { HealthStatus } from '../models/gym.models';

@Component({
  selector: 'app-system-health-card',
  standalone: true,
  imports: [LucideAngularModule],
  template: `
    <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-3">
      <div class="flex items-center justify-between gap-2">
        <h2 class="text-sm font-bold text-white flex items-center gap-2">
          <lucide-icon [img]="ActivityIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
          Backend API Health
        </h2>
        <button
          type="button"
          (click)="refresh()"
          [disabled]="loading()"
          class="inline-flex items-center gap-1 rounded-lg bg-slate-800 hover:bg-slate-700 disabled:opacity-50 px-2.5 py-1 text-[11px] font-semibold text-slate-200 transition cursor-pointer"
        >
          <lucide-icon [img]="RefreshCwIcon" class="w-3 h-3"></lucide-icon>
          {{ loading() ? 'Checking...' : 'Check' }}
        </button>
      </div>

      @if (error()) {
        <div class="rounded-xl bg-rose-500/10 border border-rose-500/30 p-3 text-xs text-rose-300">
          {{ error() }}
        </div>
      } @else {
        @if (health(); as h) {
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-2.5 text-xs">
            <div class="rounded-xl bg-slate-950 border border-slate-800 p-3 flex items-center justify-between">
              <span class="text-slate-400">Status</span>
              <span class="rounded-full bg-emerald-500/15 px-2.5 py-0.5 font-bold uppercase text-emerald-300">
                {{ h.status }}
              </span>
            </div>
            <div class="rounded-xl bg-slate-950 border border-slate-800 p-3 flex items-center justify-between gap-2">
              <span class="text-slate-400 inline-flex items-center gap-1">
                <lucide-icon [img]="ServerIcon" class="w-3.5 h-3.5 text-sky-400"></lucide-icon>
                API
              </span>
              <span class="font-mono text-[11px] text-slate-200 truncate">{{ h.backend }}</span>
            </div>
            <div class="rounded-xl bg-slate-950 border border-slate-800 p-3 flex items-center justify-between gap-2">
              <span class="text-slate-400 inline-flex items-center gap-1">
                <lucide-icon [img]="DatabaseIcon" class="w-3.5 h-3.5 text-amber-400"></lucide-icon>
                DB
              </span>
              <span class="font-mono text-[11px] text-slate-200 truncate">{{ h.database }}</span>
            </div>
          </div>
          <p class="text-[11px] text-slate-500">Last checked: {{ h.timestamp }}</p>
        }
      }
    </section>
  `,
})
export class SystemHealthCardComponent implements OnInit {
  private readonly publicApi = inject(PublicApiService);

  readonly ActivityIcon = Activity;
  readonly ServerIcon = Server;
  readonly DatabaseIcon = Database;
  readonly RefreshCwIcon = RefreshCw;

  readonly health = signal<HealthStatus | null>(null);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit() {
    void this.refresh();
  }

  async refresh() {
    this.loading.set(true);
    this.error.set(null);
    try {
      this.health.set(await this.publicApi.getHealth());
    } catch (err) {
      this.error.set(err instanceof Error ? err.message : 'Unable to reach backend /api/health');
    } finally {
      this.loading.set(false);
    }
  }
}
