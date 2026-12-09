import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Heart, MessageCircle, Send, ShieldCheck, Users, LucideAngularModule } from 'lucide-angular';
import { MemberPortalApiService } from '../../services/member-portal-api.service';
import { ToastService } from '../../services/toast.service';
import type { CommunityMessage } from '../../models/gym.models';

@Component({
  selector: 'app-member-community-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule],
  template: `
    <div class="space-y-4">
      <div>
        <h1 class="text-xl font-extrabold text-white flex items-center gap-2">
          <lucide-icon [img]="UsersIcon" class="w-5 h-5 text-emerald-400"></lucide-icon>
          Gym Community Board
        </h1>
        <p class="text-xs text-slate-400">
          Drop a workout update, share a PR win, or motivate fellow members
        </p>
      </div>

      <form (ngSubmit)="post()" class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
        <div class="flex items-center gap-1.5 overflow-x-auto pb-1">
          @for (c of categories; track c.id) {
            <button
              type="button"
              (click)="category.set(c.id)"
              [class]="category() === c.id
                ? 'shrink-0 rounded-lg px-3 py-1.5 text-xs font-semibold cursor-pointer bg-emerald-500 text-slate-950'
                : 'shrink-0 rounded-lg px-3 py-1.5 text-xs font-semibold cursor-pointer bg-slate-950 text-slate-300 border border-slate-800'"
            >
              {{ c.label }}
            </button>
          }
        </div>
        <textarea
          rows="3"
          required
          [(ngModel)]="text"
          name="communityText"
          placeholder="Drop a message for the IronPulse community..."
          class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none focus:border-emerald-500"
        ></textarea>
        <button
          type="submit"
          [disabled]="posting() || !text.trim()"
          class="inline-flex items-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-4 py-2.5 text-xs transition cursor-pointer"
        >
          <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
          {{ posting() ? 'Posting...' : 'Post to Community' }}
        </button>
      </form>

      @if (loading()) {
        <div class="py-8 text-center text-sm text-slate-400">Loading community feed...</div>
      } @else if (messages().length === 0) {
        <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
          No community posts yet. Be the first to share!
        </div>
      } @else {
        <div class="space-y-3">
          @for (m of messages(); track m.id) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
              <div class="flex items-center justify-between gap-2">
                <div class="flex items-center gap-2 flex-wrap">
                  <span class="font-bold text-sm text-white">{{ m.author_name }}</span>
                  @if (m.author_role === 'admin') {
                    <span class="inline-flex items-center gap-1 rounded-full bg-emerald-500/15 px-2 py-0.5 text-[10px] font-bold text-emerald-300">
                      <lucide-icon [img]="ShieldCheckIcon" class="w-3 h-3"></lucide-icon> Coach
                    </span>
                  } @else if (m.author_badge) {
                    <span class="rounded-full bg-amber-500/15 px-2 py-0.5 text-[10px] font-semibold text-amber-300">{{ m.author_badge }}</span>
                  }
                </div>
                <span class="rounded-full bg-slate-800 px-2.5 py-0.5 text-[10px] uppercase font-semibold text-slate-300">{{ m.category }}</span>
              </div>
              <p class="text-sm text-slate-200 leading-relaxed">{{ m.message }}</p>
              <div class="flex items-center justify-between pt-1 text-xs text-slate-500">
                <button
                  type="button"
                  (click)="toggleLike(m.id)"
                  [class]="m.liked_by_me
                    ? 'inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1 font-semibold transition cursor-pointer bg-rose-500/15 text-rose-300'
                    : 'inline-flex items-center gap-1.5 rounded-lg px-2.5 py-1 font-semibold transition cursor-pointer bg-slate-950 text-slate-400 hover:text-white'"
                >
                  <lucide-icon [img]="HeartIcon" class="w-3.5 h-3.5"></lucide-icon>
                  {{ m.likes_count }} Cheer{{ m.likes_count === 1 ? '' : 's' }}
                </button>
                <span class="inline-flex items-center gap-1 text-[11px]">
                  <lucide-icon [img]="MessageCircleIcon" class="w-3 h-3"></lucide-icon>
                  {{ m.created_at.slice(0, 16).replace('T', ' ') }}
                </span>
              </div>
            </div>
          }
        </div>
      }
    </div>
  `,
})
export class MemberCommunityPageComponent implements OnInit {
  private readonly memberApi = inject(MemberPortalApiService);
  private readonly toast = inject(ToastService);

  readonly UsersIcon = Users;
  readonly SendIcon = Send;
  readonly ShieldCheckIcon = ShieldCheck;
  readonly HeartIcon = Heart;
  readonly MessageCircleIcon = MessageCircle;

  readonly categories: Array<{ id: CommunityMessage['category']; label: string }> = [
    { id: 'motivation', label: 'Motivation' },
    { id: 'pr', label: 'PR / Milestone' },
    { id: 'question', label: 'Ask Crew' },
    { id: 'general', label: 'General' },
  ];

  readonly messages = signal<CommunityMessage[]>([]);
  readonly category = signal<CommunityMessage['category']>('motivation');
  readonly loading = signal(true);
  readonly posting = signal(false);
  text = '';

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      const res = await this.memberApi.getCommunityMessages();
      this.messages.set(res.messages);
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load community', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  async post() {
    if (!this.text.trim()) return;
    this.posting.set(true);
    try {
      await this.memberApi.postCommunityMessage({ category: this.category(), message: this.text });
      this.text = '';
      this.toast.show({ message: 'Message shared with the gym community!' });
      await this.load();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to post', type: 'error' });
    } finally {
      this.posting.set(false);
    }
  }

  async toggleLike(id: number) {
    try {
      await this.memberApi.toggleCommunityLike(id);
      await this.load();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Action failed', type: 'error' });
    }
  }
}
