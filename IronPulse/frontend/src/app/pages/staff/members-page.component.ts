import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { MessageSquare, Pencil, Plus, RefreshCw, Search, Send, Trash2, UserPlus, X, LucideAngularModule } from 'lucide-angular';
import { AdminApiService } from '../../services/admin-api.service';
import { ToastService } from '../../services/toast.service';
import type { AttendanceRecord, Member, Plan, WhatsAppLog } from '../../models/gym.models';
import { StatusBadgeComponent } from '../../components/status-badge.component';

@Component({
  selector: 'app-members-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, StatusBadgeComponent],
  template: `
    <div class="space-y-4">
      <div class="flex flex-wrap items-center justify-between gap-3">
        <div>
          <h1 class="text-xl font-extrabold text-white">Members &amp; Subscriptions</h1>
          <p class="text-xs text-slate-400">
            Manage memberships, 4-day expiry windows, renewals &amp; WhatsApp history
          </p>
        </div>
        <button
          type="button"
          (click)="addOpen.set(true)"
          class="inline-flex items-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold px-4 py-2.5 text-xs sm:text-sm transition cursor-pointer"
        >
          <lucide-icon [img]="UserPlusIcon" class="w-4 h-4"></lucide-icon>
          Add Member
        </button>
      </div>

      <div class="flex flex-col sm:flex-row gap-3">
        <div class="flex items-center gap-2.5 flex-1 rounded-xl bg-slate-900 border border-slate-800 px-3.5 focus-within:border-emerald-500">
          <lucide-icon [img]="SearchIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
          <input
            type="text"
            [ngModel]="search()"
            (ngModelChange)="onSearchChange($event)"
            placeholder="Search name, phone, email, or GYM code..."
            class="flex-1 min-w-0 bg-transparent py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none"
          />
        </div>
        <div class="flex flex-wrap items-center gap-1.5">
          @for (f of statusFilters; track f.id) {
            <button
              type="button"
              (click)="setStatusFilter(f.id)"
              [class]="statusFilter() === f.id
                ? 'shrink-0 rounded-xl px-3.5 py-2 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
                : 'shrink-0 rounded-xl px-3.5 py-2 text-xs font-semibold transition cursor-pointer bg-slate-900 text-slate-300 border border-slate-800 hover:bg-slate-800'"
            >
              {{ f.label }}
            </button>
          }
        </div>
      </div>

      @if (loading()) {
        <div class="text-sm text-slate-400 py-8 text-center">Loading members...</div>
      } @else if (members().length === 0) {
        <div class="rounded-2xl bg-slate-900 border border-slate-800 p-8 text-center text-sm text-slate-400">
          No members found.
        </div>
      } @else {
        <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-3 gap-3">
          @for (m of members(); track m.id) {
            <div
              (click)="openDetail(m.id)"
              class="rounded-2xl bg-slate-900 hover:bg-slate-900/70 border border-slate-800 hover:border-emerald-500/40 p-4 space-y-3 transition cursor-pointer"
            >
              <div class="flex items-start justify-between gap-2">
                <div>
                  <h3 class="font-bold text-white text-sm">{{ m.full_name }}</h3>
                  <p class="text-xs text-slate-400">{{ m.member_code }} • {{ m.phone }}</p>
                </div>
                <app-status-badge [status]="m.computed_status" [daysRemaining]="m.days_remaining"></app-status-badge>
              </div>
              <div class="grid grid-cols-2 gap-2 text-xs bg-slate-950/70 rounded-xl p-2.5 border border-slate-800/80">
                <div>
                  <span class="text-slate-500 block text-[10px]">Plan</span>
                  <span class="text-slate-200 font-medium">{{ m.plan_name || 'Custom' }}</span>
                </div>
                <div>
                  <span class="text-slate-500 block text-[10px]">Valid Until</span>
                  <span class="text-slate-200 font-mono">{{ m.subscription_end }}</span>
                </div>
              </div>
              <div class="flex items-center justify-between text-xs text-slate-400">
                <span>Goal: {{ m.goal }}</span>
                <span class="text-amber-300 font-semibold">🔥 {{ m.current_streak }}d streak</span>
              </div>
            </div>
          }
        </div>
      }

      @if (addOpen()) {
        <div class="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-slate-950/80 backdrop-blur-sm p-0 sm:p-4">
          <div class="w-full sm:max-w-lg rounded-t-3xl sm:rounded-2xl bg-slate-900 border border-slate-800 p-6 max-h-[90vh] overflow-y-auto">
            <div class="flex items-center justify-between mb-4">
              <h2 class="text-lg font-bold text-white flex items-center gap-2">
                <lucide-icon [img]="PlusIcon" class="w-5 h-5 text-emerald-400"></lucide-icon>
                Enroll New Member
              </h2>
              <button type="button" (click)="addOpen.set(false)" aria-label="Close modal" class="p-2 rounded-lg text-slate-400 hover:text-white">
                <lucide-icon [img]="XIcon" class="w-5 h-5"></lucide-icon>
              </button>
            </div>

            <form (ngSubmit)="createMember()" class="space-y-3">
              <div>
                <label class="block text-xs text-slate-400 mb-1">Full Name *</label>
                <input required [(ngModel)]="newName" name="newName" placeholder="e.g. Arjun Kapoor" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label class="block text-xs text-slate-400 mb-1">WhatsApp Phone *</label>
                  <input required [(ngModel)]="newPhone" name="newPhone" placeholder="+919876543210" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
                </div>
                <div>
                  <label class="block text-xs text-slate-400 mb-1">Email (optional)</label>
                  <input type="email" [(ngModel)]="newEmail" name="newEmail" placeholder="arjun@example.com" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
                </div>
              </div>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <div>
                  <label class="block text-xs text-slate-400 mb-1">Subscription Plan *</label>
                  <select [(ngModel)]="newPlanId" name="newPlanId" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white">
                    @for (p of plans(); track p.id) {
                      <option [ngValue]="p.id">{{ p.name }} ({{ p.duration_days }}d - ₹{{ p.price }})</option>
                    }
                  </select>
                </div>
                <div>
                  <label class="block text-xs text-slate-400 mb-1">Payment Method</label>
                  <select [(ngModel)]="newPaymentMethod" name="newPaymentMethod" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white">
                    <option value="upi">UPI</option>
                    <option value="cash">Cash</option>
                    <option value="card">Card</option>
                    <option value="bank_transfer">Bank Transfer</option>
                  </select>
                </div>
              </div>
              <div>
                <label class="block text-xs text-slate-400 mb-1">Fitness Goal</label>
                <input [(ngModel)]="newGoal" name="newGoal" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <button type="submit" [disabled]="creating()" class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold py-3 text-sm transition cursor-pointer mt-2">
                {{ creating() ? 'Creating...' : 'Create Member & Send Welcome WhatsApp' }}
              </button>
            </form>
          </div>
        </div>
      }

      @if (detail(); as dt) {
        <div class="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-slate-950/80 backdrop-blur-sm p-0 sm:p-4">
          <div class="w-full sm:max-w-2xl rounded-t-3xl sm:rounded-2xl bg-slate-900 border border-slate-800 p-5 sm:p-6 max-h-[90vh] overflow-y-auto space-y-5">
            <div class="flex items-start justify-between gap-3">
              <div>
                <div class="flex items-center gap-2 flex-wrap">
                  <h2 class="text-lg font-extrabold text-white">{{ dt.member.full_name }}</h2>
                  <app-status-badge [status]="dt.member.computed_status" [daysRemaining]="dt.member.days_remaining"></app-status-badge>
                </div>
                <p class="text-xs text-slate-400 mt-0.5">
                  {{ dt.member.member_code }} • {{ dt.member.phone }} • Valid {{ dt.member.subscription_start }} → {{ dt.member.subscription_end }}
                </p>
              </div>
              <div class="flex items-center gap-1">
                <button type="button" (click)="toggleEdit()" class="p-2 rounded-lg text-sky-400 hover:bg-sky-500/10" title="Edit member" aria-label="Edit member">
                  <lucide-icon [img]="PencilIcon" class="w-4 h-4"></lucide-icon>
                </button>
                <button type="button" (click)="deleteMember(dt.member.id, dt.member.full_name)" class="p-2 rounded-lg text-rose-400 hover:bg-rose-500/10" title="Delete member" aria-label="Delete member">
                  <lucide-icon [img]="Trash2Icon" class="w-4 h-4"></lucide-icon>
                </button>
                <button type="button" (click)="detail.set(null)" aria-label="Close modal" class="p-2 rounded-lg text-slate-400 hover:text-white">
                  <lucide-icon [img]="XIcon" class="w-5 h-5"></lucide-icon>
                </button>
              </div>
            </div>

            @if (editOpen()) {
              <form (ngSubmit)="saveMemberEdit()" class="rounded-xl bg-slate-950 border border-sky-500/30 p-4 space-y-3">
                <h3 class="text-xs font-bold uppercase tracking-wider text-sky-400 flex items-center gap-1.5">
                  <lucide-icon [img]="PencilIcon" class="w-3.5 h-3.5"></lucide-icon>
                  Edit Member Profile
                </h3>
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                  <input required [(ngModel)]="editName" name="editName" placeholder="Full Name" class="w-full rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <input required [(ngModel)]="editPhone" name="editPhone" placeholder="Phone" class="w-full rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <input [(ngModel)]="editEmail" name="editEmail" type="email" placeholder="Email" class="w-full rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <input [(ngModel)]="editGoal" name="editGoal" placeholder="Fitness Goal" class="w-full rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <select [(ngModel)]="editStatus" name="editStatus" class="w-full rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white">
                    <option value="active">Active</option>
                    <option value="paused">Paused</option>
                    <option value="inactive">Inactive</option>
                  </select>
                  <label class="flex items-center gap-2 rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-slate-300 cursor-pointer">
                    <input type="checkbox" [(ngModel)]="editOptIn" name="editOptIn" class="accent-emerald-500" />
                    WhatsApp Opt-In
                  </label>
                </div>
                <textarea rows="2" [(ngModel)]="editNotes" name="editNotes" placeholder="Coach notes..." class="w-full rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white"></textarea>
                <div class="flex justify-end gap-2">
                  <button type="button" (click)="editOpen.set(false)" class="rounded-xl bg-slate-800 hover:bg-slate-700 text-slate-200 font-semibold px-3.5 py-2 text-xs cursor-pointer">
                    Cancel
                  </button>
                  <button type="submit" [disabled]="busyDetail()" class="rounded-xl bg-sky-500 hover:bg-sky-400 disabled:opacity-50 text-slate-950 font-bold px-4 py-2 text-xs cursor-pointer">
                    {{ busyDetail() ? 'Saving...' : 'Save Changes' }}
                  </button>
                </div>
              </form>
            }

            <div class="rounded-xl bg-slate-950 border border-slate-800 p-4 space-y-3">
              <h3 class="text-xs font-bold uppercase tracking-wider text-emerald-400 flex items-center gap-1.5">
                <lucide-icon [img]="RefreshCwIcon" class="w-3.5 h-3.5"></lucide-icon>
                Renew Subscription
              </h3>
              <div class="flex flex-col sm:flex-row gap-2">
                <select [(ngModel)]="renewPlanId" name="renewPlanId" class="flex-1 rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white">
                  @for (p of plans(); track p.id) {
                    <option [ngValue]="p.id">{{ p.name }} (+{{ p.duration_days }} days • ₹{{ p.price }})</option>
                  }
                </select>
                <button type="button" (click)="renew()" [disabled]="busyDetail()" class="rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold px-4 py-2 text-xs transition cursor-pointer">
                  Renew &amp; Notify
                </button>
              </div>
            </div>

            <form (ngSubmit)="sendCustomWhatsApp()" class="rounded-xl bg-slate-950 border border-slate-800 p-4 space-y-2.5">
              <h3 class="text-xs font-bold uppercase tracking-wider text-sky-400 flex items-center gap-1.5">
                <lucide-icon [img]="MessageSquareIcon" class="w-3.5 h-3.5"></lucide-icon>
                Direct WhatsApp Message
              </h3>
              <div class="flex gap-2">
                <input [(ngModel)]="customMsg" name="customMsg" [placeholder]="'Send personal WhatsApp to ' + dt.member.full_name + '...'" class="flex-1 min-w-0 rounded-xl bg-slate-900 border border-slate-800 px-3 py-2 text-xs text-white" />
                <button type="submit" [disabled]="busyDetail() || !customMsg.trim()" class="shrink-0 inline-flex items-center gap-1 rounded-xl bg-sky-500 hover:bg-sky-400 text-slate-950 font-bold px-3.5 py-2 text-xs cursor-pointer">
                  <lucide-icon [img]="SendIcon" class="w-3.5 h-3.5"></lucide-icon>
                  Send
                </button>
              </div>
            </form>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
              <div class="space-y-2">
                <h4 class="text-xs font-bold text-slate-300">Recent WhatsApp Logs</h4>
                <div class="space-y-2 max-h-44 overflow-y-auto">
                  @if (dt.whatsappLogs.length === 0) {
                    <p class="text-xs text-slate-500">No messages sent yet.</p>
                  } @else {
                    @for (log of dt.whatsappLogs; track log.id) {
                      <div class="rounded-lg bg-slate-950 border border-slate-800 p-2.5 text-[11px]">
                        <div class="flex justify-between text-slate-400 mb-1">
                          <span class="uppercase font-semibold text-emerald-400">{{ log.message_type.replace('_', ' ') }}</span>
                          <span>{{ log.created_at.slice(0, 16).replace('T', ' ') }}</span>
                        </div>
                        <p class="text-slate-200">{{ log.message_body }}</p>
                      </div>
                    }
                  }
                </div>
              </div>

              <div class="space-y-2">
                <h4 class="text-xs font-bold text-slate-300">Recent Attendance</h4>
                <div class="space-y-2 max-h-44 overflow-y-auto">
                  @if (dt.attendanceHistory.length === 0) {
                    <p class="text-xs text-slate-500">No attendance recorded yet.</p>
                  } @else {
                    @for (a of dt.attendanceHistory; track a.id) {
                      <div class="flex items-center justify-between rounded-lg bg-slate-950 border border-slate-800 px-3 py-2 text-xs">
                        <span class="font-mono text-slate-200">{{ a.attendance_date }}</span>
                        <span class="text-emerald-300 text-[11px]">{{ a.check_in_time.slice(11, 16) }} ({{ a.source }})</span>
                      </div>
                    }
                  }
                </div>
              </div>
            </div>
          </div>
        </div>
      }
    </div>
  `,
})
export class MembersPageComponent implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);

  readonly UserPlusIcon = UserPlus;
  readonly SearchIcon = Search;
  readonly PlusIcon = Plus;
  readonly XIcon = X;
  readonly Trash2Icon = Trash2;
  readonly RefreshCwIcon = RefreshCw;
  readonly MessageSquareIcon = MessageSquare;
  readonly SendIcon = Send;
  readonly PencilIcon = Pencil;

  readonly statusFilters = [
    { id: 'all', label: 'All' },
    { id: 'active', label: 'Active' },
    { id: 'expiring_soon', label: 'Expiring ≤4d' },
    { id: 'expired', label: 'Expired' },
  ];

  readonly members = signal<Member[]>([]);
  readonly plans = signal<Plan[]>([]);
  readonly search = signal('');
  readonly statusFilter = signal('all');
  readonly loading = signal(true);
  readonly addOpen = signal(false);
  readonly editOpen = signal(false);
  readonly creating = signal(false);
  readonly busyDetail = signal(false);
  readonly detail = signal<{
    member: Member;
    attendanceHistory: AttendanceRecord[];
    payments: Array<{ id: number; amount: number; payment_method: string; period_start: string; period_end: string; paid_at: string; plan_name: string | null; notes: string }>;
    whatsappLogs: WhatsAppLog[];
  } | null>(null);

  newName = '';
  newPhone = '';
  newEmail = '';
  newGoal = 'Strength & Fitness';
  newPlanId = 1;
  newPaymentMethod = 'upi';
  renewPlanId = 1;
  customMsg = '';
  editName = '';
  editPhone = '';
  editEmail = '';
  editGoal = '';
  editStatus = 'active';
  editOptIn = true;
  editNotes = '';

  ngOnInit() {
    void this.loadAll();
  }

  async loadAll() {
    try {
      const [mRes, pRes] = await Promise.all([
        this.adminApi.getMembers({ search: this.search(), status: this.statusFilter() }),
        this.adminApi.getPlans(),
      ]);
      this.members.set(mRes.members);
      this.plans.set(pRes.plans);
      if (pRes.plans.length > 0 && !pRes.plans.some((p) => p.id === this.newPlanId)) {
        this.newPlanId = pRes.plans[0].id;
      }
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load members', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  onSearchChange(val: string) {
    this.search.set(val);
    void this.loadAll();
  }

  setStatusFilter(val: string) {
    this.statusFilter.set(val);
    void this.loadAll();
  }

  async openDetail(id: number) {
    try {
      const res = await this.adminApi.getMemberDetail(id);
      this.detail.set(res);
      this.editOpen.set(false);
      this.renewPlanId = res.member.plan_id ?? this.plans()[0]?.id ?? 1;
      this.editName = res.member.full_name;
      this.editPhone = res.member.phone;
      this.editEmail = res.member.email;
      this.editGoal = res.member.goal;
      this.editStatus = res.member.status || 'active';
      this.editOptIn = res.member.whatsapp_opt_in === 1;
      this.editNotes = res.member.notes || '';
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load member', type: 'error' });
    }
  }

  toggleEdit() {
    this.editOpen.update((v) => !v);
  }

  async saveMemberEdit() {
    const dt = this.detail();
    if (!dt) return;
    this.busyDetail.set(true);
    try {
      await this.adminApi.updateMember(dt.member.id, {
        full_name: this.editName,
        phone: this.editPhone,
        email: this.editEmail,
        goal: this.editGoal,
        status: this.editStatus,
        whatsapp_opt_in: this.editOptIn,
        notes: this.editNotes,
      });
      this.toast.show({ message: `Updated ${this.editName}` });
      this.editOpen.set(false);
      await this.openDetail(dt.member.id);
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Update failed', type: 'error' });
    } finally {
      this.busyDetail.set(false);
    }
  }

  async createMember() {
    this.creating.set(true);
    try {
      const res = await this.adminApi.createMember({
        full_name: this.newName,
        phone: this.newPhone,
        email: this.newEmail,
        goal: this.newGoal,
        plan_id: Number(this.newPlanId),
        payment_method: this.newPaymentMethod,
        whatsapp_opt_in: true,
        send_welcome_whatsapp: true,
      });
      this.toast.show({ message: `Added ${res.member.full_name} (${res.member.member_code}) + welcome WhatsApp sent!` });
      this.addOpen.set(false);
      this.newName = '';
      this.newPhone = '';
      this.newEmail = '';
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to create member', type: 'error' });
    } finally {
      this.creating.set(false);
    }
  }

  async renew() {
    const dt = this.detail();
    if (!dt) return;
    this.busyDetail.set(true);
    try {
      const res = await this.adminApi.renewMember(dt.member.id, { plan_id: this.renewPlanId });
      this.toast.show({ message: `Renewed ${res.member.full_name} until ${res.newEnd}` });
      await this.openDetail(dt.member.id);
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Renewal failed', type: 'error' });
    } finally {
      this.busyDetail.set(false);
    }
  }

  async sendCustomWhatsApp() {
    const dt = this.detail();
    if (!dt || !this.customMsg.trim()) return;
    this.busyDetail.set(true);
    try {
      await this.adminApi.sendCustomWhatsApp(dt.member.id, this.customMsg);
      this.toast.show({ message: `WhatsApp sent to ${dt.member.full_name}` });
      this.customMsg = '';
      await this.openDetail(dt.member.id);
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to send WhatsApp', type: 'error' });
    } finally {
      this.busyDetail.set(false);
    }
  }

  async deleteMember(id: number, name: string) {
    if (!confirm(`Delete member ${name}? This removes their attendance and payment history.`)) return;
    try {
      await this.adminApi.deleteMember(id);
      this.toast.show({ message: `Removed ${name}` });
      this.detail.set(null);
      await this.loadAll();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Delete failed', type: 'error' });
    }
  }
}
