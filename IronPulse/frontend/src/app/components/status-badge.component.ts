import { Component, input } from '@angular/core';
import type { ComputedStatus } from '../models/gym.models';

@Component({
  selector: 'app-status-badge',
  standalone: true,
  template: `
    @if (status() === 'expiring_soon') {
      <span class="inline-flex items-center gap-1 rounded-full bg-amber-500/15 px-2.5 py-0.5 text-xs font-semibold text-amber-300 ring-1 ring-amber-500/30">
        <span class="h-1.5 w-1.5 rounded-full bg-amber-400 animate-pulse"></span>
        {{ expiringLabel() }}
      </span>
    } @else if (status() === 'expired') {
      <span class="inline-flex items-center gap-1 rounded-full bg-rose-500/15 px-2.5 py-0.5 text-xs font-semibold text-rose-300 ring-1 ring-rose-500/30">
        {{ expiredLabel() }}
      </span>
    } @else if (status() === 'paused') {
      <span class="inline-flex items-center rounded-full bg-slate-700/60 px-2.5 py-0.5 text-xs font-medium text-slate-300">
        Paused
      </span>
    } @else if (status() === 'inactive') {
      <span class="inline-flex items-center rounded-full bg-slate-800 px-2.5 py-0.5 text-xs font-medium text-slate-400">
        Inactive
      </span>
    } @else {
      <span class="inline-flex items-center gap-1 rounded-full bg-emerald-500/15 px-2.5 py-0.5 text-xs font-semibold text-emerald-300 ring-1 ring-emerald-500/30">
        <span class="h-1.5 w-1.5 rounded-full bg-emerald-400"></span>
        Active
      </span>
    }
  `,
})
export class StatusBadgeComponent {
  readonly status = input.required<ComputedStatus>();
  readonly daysRemaining = input<number | undefined>(undefined);

  expiringLabel(): string {
    const d = this.daysRemaining();
    if (d === 0) return 'Expires Today';
    if (d === 1) return '1 day left';
    return `${d ?? ''}d left`;
  }

  expiredLabel(): string {
    const d = this.daysRemaining();
    return d !== undefined ? `Expired (${Math.abs(d)}d ago)` : 'Expired';
  }
}
