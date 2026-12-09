import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  Heart,
  MessageCircle,
  Send,
  ShieldCheck,
  Trash2,
  Users,
  LucideAngularModule,
} from 'lucide-angular';
import { AdminApiService } from '../../services/admin-api.service';
import { ToastService } from '../../services/toast.service';
import type { CommunityMessage } from '../../models/gym.models';

type AdminCommunityCategory = 'motivation' | 'milestone' | 'tip' | 'challenge';

@Component({
  selector: 'app-admin-community-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule],
  template: `
    <div class="space-y-4">
      <div>
        <h1 class="text-xl font-extrabold text-white flex items-center gap-2">
          <lucide-icon [img]="UsersIcon" class="w-5 h-5 text-emerald-400"></lucide-icon>
          Community Board &amp; Moderation
        </h1>
        <p class="text-xs text-slate-400">
          Post official coach updates and moderate member community messages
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
          name="adminCommunityText"
          placeholder="Post a coach motivation message, workout tip, or weekly challenge..."
          class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none focus:border-emerald-500"
        ></textarea>
        <button
          type="submit"
          [disabled]="posting() || !text.trim()"
          class="inline-flex items-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-4 py-2.5 text-xs transition cursor-pointer"
        >
          <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
          {{ posting() ? 'Posting...' : 'Post as Coach' }}
        </button>
      </form>

      @if (loading()) {
        <div class="py-8 text-center text-sm text-slate-400">Loading community feed...</div>
      } @else if (messages().length === 0) {
        <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
          No community posts yet. Start the conversation above!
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
                    <span class="rounded-full bg-amber-500/15 px-2 py-0.5 text-[10px] font-semibold text-amber-300">
                      {{ m.author_badge }}
                    </span>
                  }
                </div>
                <div class="flex items-center gap-2">
                  <span class="rounded-full bg-slate-800 px-2.5 py-0.5 text-[10px] uppercase font-semibold text-slate-300">
                    {{ m.category }}
                  </span>
                  <button
                    type="button"
                    (click)="deleteMessage(m.id)"
                    [disabled]="deletingId() === m.id"
                    class="p-1.5 rounded-lg text-rose-400 hover:bg-rose-500/10 disabled:opacity-50 transition cursor-pointer"
                    title="Delete community post"
                    aria-label="Delete community post"
                  >
                    <lucide-icon [img]="Trash2Icon" class="w-4 h-4"></lucide-icon>
                  </button>
                </div>
              </div>
              <p class="text-sm text-slate-200 leading-relaxed">{{ m.message }}</p>
              <div class="flex items-center justify-between pt-1 text-xs text-slate-500">
                <span class="inline-flex items-center gap-1.5 text-slate-400">
                  <lucide-icon [img]="HeartIcon" class="w-3.5 h-3.5 text-rose-400"></lucide-icon>
                  {{ m.likes_count }} Cheer{{ m.likes_count === 1 ? '' : 's' }}
                </span>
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
export class AdminCommunityPageComponent implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);

  readonly UsersIcon = Users;
  readonly SendIcon = Send;
  readonly ShieldCheckIcon = ShieldCheck;
  readonly Trash2Icon = Trash2;
  readonly HeartIcon = Heart;
  readonly MessageCircleIcon = MessageCircle;

  readonly categories: Array<{ id: AdminCommunityCategory; label: string }> = [
    { id: 'motivation', label: 'Motivation' },
    { id: 'tip', label: 'Coach Tip' },
    { id: 'challenge', label: 'Challenge' },
    { id: 'milestone', label: 'Milestone' },
  ];

  readonly messages = signal<CommunityMessage[]>([]);
  readonly category = signal<AdminCommunityCategory>('motivation');
  readonly loading = signal(true);
  readonly posting = signal(false);
  readonly deletingId = signal<number | null>(null);
  text = '';

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      const res = await this.adminApi.getAdminCommunity();
      this.messages.set(res.messages);
    } catch (err) {
      this.toast.show({
        message: err instanceof Error ? err.message : 'Failed to load community posts',
        type: 'error',
      });
    } finally {
      this.loading.set(false);
    }
  }

  async post() {
    if (!this.text.trim()) return;
    this.posting.set(true);
    try {
      await this.adminApi.postAdminCommunity({
        category: this.category(),
        message: this.text.trim(),
      });
      this.text = '';
      this.toast.show({ message: 'Coach post published to community board!' });
      await this.load();
    } catch (err) {
      this.toast.show({
        message: err instanceof Error ? err.message : 'Failed to publish post',
        type: 'error',
      });
    } finally {
      this.posting.set(false);
    }
  }

  async deleteMessage(id: number) {
    this.deletingId.set(id);
    try {
      await this.adminApi.deleteAdminCommunity(id);
      this.toast.show({ message: 'Community post deleted' });
      await this.load();
    } catch (err) {
      this.toast.show({
        message: err instanceof Error ? err.message : 'Failed to delete post',
        type: 'error',
      });
    } finally {
      this.deletingId.set(null);
    }
  }
}
