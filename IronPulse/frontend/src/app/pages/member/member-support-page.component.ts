import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CheckCircle2, CreditCard, HelpCircle, KeyRound, MessageSquare, Send, LucideAngularModule } from 'lucide-angular';
import { MemberPortalApiService } from '../../services/member-portal-api.service';
import { ToastService } from '../../services/toast.service';
import type { MemberOverview, MemberQuery } from '../../models/gym.models';

@Component({
  selector: 'app-member-support-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule],
  template: `
    @if (loading()) {
      <div class="py-8 text-center text-sm text-slate-400">Loading support &amp; membership...</div>
    } @else {
      <div class="space-y-5">
        <div>
          <h1 class="text-xl font-extrabold text-white">Query Admin &amp; Membership</h1>
          <p class="text-xs text-slate-400">
            Ask coaches about workouts, diet, or membership renewals &amp; view payment receipts
          </p>
        </div>

        <form (ngSubmit)="submitQuery()" class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
          <h2 class="text-sm font-bold text-white flex items-center gap-2">
            <lucide-icon [img]="HelpCircleIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
            Send Query to Admin / Coach
          </h2>
          <div class="grid grid-cols-1 sm:grid-cols-3 gap-2.5">
            <div class="sm:col-span-2">
              <label for="query-subject" class="block text-[11px] font-medium text-slate-300 mb-1">Subject</label>
              <input
                id="query-subject"
                required
                [(ngModel)]="subject"
                name="subject"
                placeholder="Subject (e.g. Diet tweak or Plan upgrade)"
                class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-xs text-white focus:outline-none focus:border-emerald-500"
              />
            </div>
            <div>
              <label for="query-category" class="block text-[11px] font-medium text-slate-300 mb-1">Category</label>
              <select id="query-category" [(ngModel)]="category" name="category" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2.5 text-xs text-white">
                <option value="training">Training / Form</option>
                <option value="diet">Meal / Diet</option>
                <option value="membership">Membership / Renewal</option>
                <option value="facility">Gym Facility</option>
                <option value="other">Other</option>
              </select>
            </div>
          </div>
          <div>
            <label for="query-message" class="block text-[11px] font-medium text-slate-300 mb-1">Message</label>
            <textarea
              id="query-message"
              required
              rows="3"
              [(ngModel)]="message"
              name="message"
              placeholder="Describe your question for the gym admin or coach..."
              class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-xs text-white focus:outline-none focus:border-emerald-500"
            ></textarea>
          </div>
          <button
            type="submit"
            [disabled]="submitting()"
            class="inline-flex items-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-4 py-2.5 text-xs transition cursor-pointer"
          >
            <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
            {{ submitting() ? 'Sending...' : 'Send Query to Admin' }}
          </button>
        </form>

        <section class="space-y-2.5">
          <h2 class="text-sm font-bold text-white flex items-center gap-2">
            <lucide-icon [img]="MessageSquareIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
            My Queries ({{ queries().length }})
          </h2>
          @if (queries().length === 0) {
            <div class="rounded-2xl bg-slate-900 border border-slate-800 p-6 text-center text-xs text-slate-400">
              No queries sent yet.
            </div>
          } @else {
            @for (q of queries(); track q.id) {
              <div class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-2.5">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <div>
                    <h3 class="text-sm font-bold text-white">{{ q.subject }}</h3>
                    <p class="text-[11px] text-slate-400 uppercase">{{ q.category }}</p>
                  </div>
                  <span
                    [class]="q.status === 'open'
                      ? 'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase bg-amber-500/15 text-amber-300'
                      : 'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase bg-emerald-500/15 text-emerald-300'"
                  >
                    {{ q.status }}
                  </span>
                </div>
                <p class="text-xs text-slate-300">{{ q.message }}</p>
                @if (q.admin_reply) {
                  <div class="rounded-xl bg-emerald-950/30 border border-emerald-500/30 p-3 space-y-1">
                    <p class="text-[11px] font-bold text-emerald-300 flex items-center gap-1">
                      <lucide-icon [img]="CheckCircleIcon" class="w-3.5 h-3.5"></lucide-icon> Admin / Coach Reply
                    </p>
                    <p class="text-xs text-slate-100">{{ q.admin_reply }}</p>
                  </div>
                }
              </div>
            }
          }
        </section>

        <div class="grid grid-cols-1 lg:grid-cols-2 gap-4">
          <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3">
            <h2 class="text-sm font-bold text-white flex items-center gap-2">
              <lucide-icon [img]="CreditCardIcon" class="w-4 h-4 text-teal-400"></lucide-icon>
              Membership Payments
            </h2>
            @if (!overview() || overview()!.payments.length === 0) {
              <p class="text-xs text-slate-400">No payments recorded yet.</p>
            } @else {
              <div class="space-y-2">
                @for (p of overview()!.payments; track p.id) {
                  <div class="flex items-center justify-between rounded-xl bg-slate-950/70 border border-slate-800 px-3 py-2.5 text-xs">
                    <div>
                      <p class="font-bold text-white">{{ p.plan_name || 'Membership' }}</p>
                      <p class="text-[11px] text-slate-400">
                        {{ p.period_start }} → {{ p.period_end }} • {{ p.payment_method.toUpperCase() }}
                      </p>
                    </div>
                    <span class="font-extrabold text-emerald-300">{{ overview()!.currencySymbol }}{{ p.amount }}</span>
                  </div>
                }
              </div>
            }
          </section>

          <form (ngSubmit)="changePin()" class="rounded-2xl bg-slate-900 border border-slate-800 p-4 space-y-3 h-fit">
            <h2 class="text-sm font-bold text-white flex items-center gap-2">
              <lucide-icon [img]="KeyRoundIcon" class="w-4 h-4 text-amber-400"></lucide-icon>
              Change Member Login PIN
            </h2>
            <p class="text-[11px] text-slate-400">Default demo PIN is 1234.</p>
            <div class="grid grid-cols-2 gap-2">
              <div>
                <label for="current-pin" class="block text-[11px] font-medium text-slate-300 mb-1">Current PIN</label>
                <input id="current-pin" type="password" required minlength="4" [(ngModel)]="currentPin" name="currentPin" placeholder="Current PIN" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              </div>
              <div>
                <label for="new-pin" class="block text-[11px] font-medium text-slate-300 mb-1">New PIN</label>
                <input id="new-pin" type="password" required minlength="4" [(ngModel)]="newPin" name="newPin" placeholder="New PIN (4+ chars)" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              </div>
            </div>
            <button type="submit" [disabled]="updatingPin()" class="rounded-xl bg-slate-800 hover:bg-slate-700 text-white font-semibold px-4 py-2 text-xs cursor-pointer">
              {{ updatingPin() ? 'Updating...' : 'Update PIN' }}
            </button>
          </form>
        </div>
      </div>
    }
  `,
})
export class MemberSupportPageComponent implements OnInit {
  private readonly memberApi = inject(MemberPortalApiService);
  private readonly toast = inject(ToastService);

  readonly HelpCircleIcon = HelpCircle;
  readonly SendIcon = Send;
  readonly MessageSquareIcon = MessageSquare;
  readonly CheckCircleIcon = CheckCircle2;
  readonly CreditCardIcon = CreditCard;
  readonly KeyRoundIcon = KeyRound;

  readonly queries = signal<MemberQuery[]>([]);
  readonly overview = signal<MemberOverview | null>(null);
  readonly loading = signal(true);
  readonly submitting = signal(false);
  readonly updatingPin = signal(false);

  subject = '';
  category: MemberQuery['category'] = 'training';
  message = '';
  currentPin = '';
  newPin = '';

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      const [qRes, oRes] = await Promise.all([
        this.memberApi.getQueries(),
        this.memberApi.getOverview(),
      ]);
      this.queries.set(qRes.queries);
      this.overview.set(oRes);
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load support', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  async submitQuery() {
    this.submitting.set(true);
    try {
      await this.memberApi.createQuery({ subject: this.subject, category: this.category, message: this.message });
      this.toast.show({ message: 'Query sent to gym admin & coach!' });
      this.subject = '';
      this.message = '';
      await this.load();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to send query', type: 'error' });
    } finally {
      this.submitting.set(false);
    }
  }

  async changePin() {
    this.updatingPin.set(true);
    try {
      await this.memberApi.updatePin(this.currentPin, this.newPin);
      this.toast.show({ message: 'Login PIN updated successfully!' });
      this.currentPin = '';
      this.newPin = '';
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to update PIN', type: 'error' });
    } finally {
      this.updatingPin.set(false);
    }
  }
}
