import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CheckCircle2, Plus, Save, Settings, Smartphone, Tag, LucideAngularModule } from 'lucide-angular';
import { AdminApiService } from '../../services/admin-api.service';
import { ToastService } from '../../services/toast.service';
import type { GymSettings, Plan } from '../../models/gym.models';
import { SystemHealthCardComponent } from '../../components/system-health-card.component';

@Component({
  selector: 'app-settings-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, SystemHealthCardComponent],
  template: `
    @if (loading() || !settings) {
      <div class="py-8 text-center text-sm text-slate-400">Loading settings...</div>
    } @else {
      <div class="space-y-5">
        <div>
          <h1 class="text-xl font-extrabold text-white">Gym Settings &amp; Plans</h1>
          <p class="text-xs text-slate-400">
            Configure automation schedules, WhatsApp gateway, OAuth2, membership plans &amp; mobile access
          </p>
        </div>

        <section class="rounded-2xl bg-gradient-to-br from-sky-500/15 via-slate-900 to-slate-950 border border-sky-500/30 p-4 space-y-1.5">
          <div class="flex items-center gap-2 text-sky-300 font-bold text-sm">
            <lucide-icon [img]="SmartphoneIcon" class="w-4 h-4"></lucide-icon>
            Operate Directly From Your Mobile Phone
          </div>
          <p class="text-xs text-slate-300 leading-relaxed">
            Open this app URL on your Android or iPhone browser over Wi-Fi and tap
            <span class="font-semibold text-white">Add to Home Screen</span> to install
            <span class="font-semibold text-emerald-300">{{ settings.gym_name }}</span> as a full-screen mobile app.
          </p>
        </section>

        <div class="grid grid-cols-1 lg:grid-cols-3 gap-5">
          <form (ngSubmit)="saveSettings()" class="lg:col-span-2 rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-4">
            <h2 class="text-sm font-bold text-white flex items-center gap-2">
              <lucide-icon [img]="SettingsIcon" class="w-4 h-4 text-emerald-400"></lucide-icon>
              Gym &amp; Automation Preferences
            </h2>

            <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
              <div>
                <label class="block text-xs text-slate-400 mb-1">Gym Name</label>
                <input [(ngModel)]="settings.gym_name" name="gymName" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <div>
                <label class="block text-xs text-slate-400 mb-1">Currency Symbol</label>
                <input [(ngModel)]="settings.currency_symbol" name="currencySymbol" maxlength="4" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
            </div>

            <div class="grid grid-cols-1 sm:grid-cols-3 gap-3 pt-2 border-t border-slate-800">
              <div>
                <label class="block text-xs text-slate-400 mb-1">Renewal Alert Window (days)</label>
                <input type="number" min="1" max="30" [(ngModel)]="settings.renewal_alert_days_before" name="renewalDays" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <div>
                <label class="block text-xs text-slate-400 mb-1">Daily Greeting Time</label>
                <input type="time" [(ngModel)]="settings.daily_greeting_time" name="greetingTime" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <div>
                <label class="block text-xs text-slate-400 mb-1">Renewal Alert Time</label>
                <input type="time" [(ngModel)]="settings.renewal_alert_time" name="renewalTime" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
            </div>

            <div class="flex flex-wrap gap-4 pt-2">
              <label class="inline-flex items-center gap-2 text-xs text-slate-200 cursor-pointer">
                <input type="checkbox" [(ngModel)]="settings.daily_greeting_enabled" name="greetingEn" class="rounded accent-emerald-500" />
                Auto Daily Greetings
              </label>
              <label class="inline-flex items-center gap-2 text-xs text-slate-200 cursor-pointer">
                <input type="checkbox" [(ngModel)]="settings.renewal_alert_enabled" name="renewalEn" class="rounded accent-emerald-500" />
                Auto Renewal Alerts
              </label>
              <label class="inline-flex items-center gap-2 text-xs text-slate-200 cursor-pointer">
                <input type="checkbox" [(ngModel)]="settings.announcement_scheduler_enabled" name="annEn" class="rounded accent-emerald-500" />
                Auto Scheduled Broadcasts
              </label>
            </div>

            <div class="pt-2 border-t border-slate-800 space-y-3">
              <div>
                <label class="block text-xs text-slate-400 mb-1">WhatsApp Provider</label>
                <select [(ngModel)]="settings.whatsapp_provider" name="waProvider" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white">
                  <option value="simulator">Built-in Simulator (Safe Testing)</option>
                  <option value="meta_cloud">Meta WhatsApp Cloud API</option>
                  <option value="twilio">Twilio WhatsApp API</option>
                </select>
              </div>
              @if (settings.whatsapp_provider === 'meta_cloud') {
                <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                  <input [(ngModel)]="settings.whatsapp_phone_number_id" name="waPhoneId" placeholder="Phone Number ID" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <input type="password" [(ngModel)]="settings.whatsapp_access_token" name="waToken" placeholder="Access Token" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                </div>
              }
              @if (settings.whatsapp_provider === 'twilio') {
                <div class="grid grid-cols-1 sm:grid-cols-3 gap-3">
                  <input [(ngModel)]="settings.twilio_account_sid" name="twSid" placeholder="Account SID" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <input type="password" [(ngModel)]="settings.twilio_auth_token" name="twAuth" placeholder="Auth Token" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                  <input [(ngModel)]="settings.twilio_whatsapp_from" name="twFrom" placeholder="whatsapp:+14155238886" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                </div>
              }
            </div>

            <div class="pt-2 border-t border-slate-800 space-y-3">
              <h3 class="text-xs font-bold uppercase tracking-wider text-sky-400">OAuth2 Sign-In Providers (Optional)</h3>
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-3">
                <input [(ngModel)]="settings.google_client_id" name="gId" placeholder="Google Client ID" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                <input type="password" [(ngModel)]="settings.google_client_secret" name="gSec" placeholder="Google Client Secret" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                <input [(ngModel)]="settings.github_client_id" name="ghId" placeholder="GitHub Client ID" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                <input type="password" [(ngModel)]="settings.github_client_secret" name="ghSec" placeholder="GitHub Client Secret" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              </div>
            </div>

            <button type="submit" [disabled]="saving()" class="inline-flex items-center gap-2 rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold px-5 py-2.5 text-sm transition cursor-pointer">
              <lucide-icon [img]="SaveIcon" class="w-4 h-4"></lucide-icon>
              {{ saving() ? 'Saving...' : 'Save Settings' }}
            </button>
          </form>

          <section class="rounded-2xl bg-slate-900 border border-slate-800 p-4 sm:p-5 space-y-4 h-fit">
            <h2 class="text-sm font-bold text-white flex items-center gap-2">
              <lucide-icon [img]="TagIcon" class="w-4 h-4 text-teal-400"></lucide-icon>
              Membership Plans
            </h2>
            <div class="space-y-2.5">
              @for (p of plans(); track p.id) {
                <div class="rounded-xl bg-slate-950 border border-slate-800 p-3 flex items-center justify-between gap-2">
                  <div>
                    <p class="text-xs font-bold text-white">{{ p.name }}</p>
                    <p class="text-[11px] text-slate-400">{{ p.duration_days }} days • {{ settings.currency_symbol }}{{ p.price }}</p>
                  </div>
                  <button type="button" (click)="togglePlan(p)" [class]="p.is_active === 1 ? 'inline-flex items-center gap-1 rounded-lg px-2.5 py-1 text-[11px] font-semibold cursor-pointer bg-emerald-500/15 text-emerald-300' : 'inline-flex items-center gap-1 rounded-lg px-2.5 py-1 text-[11px] font-semibold cursor-pointer bg-slate-800 text-slate-400'">
                    <lucide-icon [img]="CheckCircleIcon" class="w-3 h-3"></lucide-icon>
                    {{ p.is_active === 1 ? 'Active' : 'Off' }}
                  </button>
                </div>
              }
            </div>

            <form (ngSubmit)="createPlan()" class="pt-3 border-t border-slate-800 space-y-2.5">
              <h3 class="text-xs font-bold text-slate-300 flex items-center gap-1">
                <lucide-icon [img]="PlusIcon" class="w-3.5 h-3.5 text-emerald-400"></lucide-icon>
                Add Plan
              </h3>
              <input required [(ngModel)]="planName" name="planName" placeholder="Plan name (e.g. Student Monthly)" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              <div class="grid grid-cols-2 gap-2">
                <input required type="number" min="1" [(ngModel)]="planDays" name="planDays" placeholder="Days" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
                <input required type="number" min="0" [(ngModel)]="planPrice" name="planPrice" placeholder="Price" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              </div>
              <input [(ngModel)]="planDesc" name="planDesc" placeholder="Short description (optional)" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-xs text-white" />
              <button type="submit" [disabled]="creatingPlan()" class="w-full rounded-xl bg-slate-800 hover:bg-slate-700 text-white font-semibold py-2 text-xs cursor-pointer">
                {{ creatingPlan() ? 'Adding...' : 'Create Plan' }}
              </button>
            </form>
          </section>
        </div>

        <app-system-health-card></app-system-health-card>
      </div>
    }
  `,
})
export class SettingsPageComponent implements OnInit {
  private readonly adminApi = inject(AdminApiService);
  private readonly toast = inject(ToastService);

  readonly SmartphoneIcon = Smartphone;
  readonly SettingsIcon = Settings;
  readonly SaveIcon = Save;
  readonly TagIcon = Tag;
  readonly CheckCircleIcon = CheckCircle2;
  readonly PlusIcon = Plus;

  settings: GymSettings | null = null;
  readonly plans = signal<Plan[]>([]);
  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly creatingPlan = signal(false);

  planName = '';
  planDays = '30';
  planPrice = '1500';
  planDesc = '';

  ngOnInit() {
    void this.load();
  }

  async load() {
    try {
      const [sRes, pRes] = await Promise.all([this.adminApi.getSettings(), this.adminApi.getPlans()]);
      this.settings = sRes.settings;
      this.plans.set(pRes.plans);
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed to load settings', type: 'error' });
    } finally {
      this.loading.set(false);
    }
  }

  async saveSettings() {
    if (!this.settings) return;
    this.saving.set(true);
    try {
      const res = await this.adminApi.updateSettings(this.settings);
      this.settings = res.settings;
      this.toast.show({ message: 'Gym & automation settings saved!' });
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Save failed', type: 'error' });
    } finally {
      this.saving.set(false);
    }
  }

  async createPlan() {
    this.creatingPlan.set(true);
    try {
      await this.adminApi.createPlan({
        name: this.planName,
        duration_days: Number(this.planDays),
        price: Number(this.planPrice),
        description: this.planDesc,
      });
      this.toast.show({ message: 'Membership plan added!' });
      this.planName = '';
      this.planDesc = '';
      await this.load();
    } catch (err) {
      this.toast.show({ message: err instanceof Error ? err.message : 'Failed', type: 'error' });
    } finally {
      this.creatingPlan.set(false);
    }
  }

  async togglePlan(plan: Plan) {
    await this.adminApi.updatePlan(plan.id, { is_active: plan.is_active !== 1 });
    await this.load();
  }
}
