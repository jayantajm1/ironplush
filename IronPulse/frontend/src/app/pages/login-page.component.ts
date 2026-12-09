import { Component, OnInit, inject, input, output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import {
  Dumbbell,
  KeyRound,
  Lock,
  Mail,
  Phone,
  QrCode,
  ShieldCheck,
  Target,
  User,
  UserPlus,
  Users,
  X,
  LucideAngularModule,
} from 'lucide-angular';
import { setStoredToken } from '../services/api-client';
import { AuthApiService } from '../services/auth-api.service';
import { PublicApiService } from '../services/public-api.service';
import { AuthService } from '../services/auth.service';
import type { AuthUser, OAuthProvidersStatus, Plan } from '../models/gym.models';
import { KioskModalComponent } from '../components/kiosk-modal.component';

@Component({
  selector: 'app-login-page',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, KioskModalComponent],
  template: `
    <div class="min-h-screen flex flex-col items-center justify-center bg-slate-950 px-4 py-8">
      <div class="w-full max-w-md space-y-4">
        <div class="text-center space-y-2">
          <div class="mx-auto w-14 h-14 rounded-2xl bg-gradient-to-br from-emerald-400 to-teal-600 flex items-center justify-center shadow-lg shadow-emerald-500/25">
            <lucide-icon [img]="DumbbellIcon" class="w-7 h-7 text-slate-950"></lucide-icon>
          </div>
          <h1 class="text-2xl font-extrabold tracking-tight text-white">IronPulse Gym</h1>
          <p class="text-sm text-slate-400">
            Mobile Member Portal, Daily Workouts, Meals &amp; Gym Control
          </p>
        </div>

        <div class="grid grid-cols-2 gap-1 rounded-2xl bg-slate-900 border border-slate-800 p-1">
          <button
            type="button"
            (click)="setRole('member')"
            [class]="role() === 'member'
              ? 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
              : 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
          >
            <lucide-icon [img]="UserIcon" class="w-4 h-4"></lucide-icon>
            Member
          </button>
          <button
            type="button"
            (click)="setRole('staff')"
            [class]="role() === 'staff'
              ? 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 text-xs font-bold transition cursor-pointer bg-emerald-500 text-slate-950'
              : 'inline-flex items-center justify-center gap-1.5 rounded-xl py-2.5 text-xs font-bold transition cursor-pointer text-slate-300 hover:text-white'"
          >
            <lucide-icon [img]="UsersIcon" class="w-4 h-4"></lucide-icon>
            Staff / Admin
          </button>
        </div>

        <div class="rounded-2xl bg-slate-900/90 border border-slate-800 p-5 sm:p-6 space-y-4 shadow-xl">
          <div class="grid grid-cols-2 gap-1 rounded-xl bg-slate-950 border border-slate-800 p-1">
            <button
              type="button"
              (click)="setAction('signin')"
              [class]="action() === 'signin'
                ? 'rounded-lg py-2 text-xs font-bold transition cursor-pointer bg-slate-800 text-white'
                : 'rounded-lg py-2 text-xs font-bold transition cursor-pointer text-slate-400 hover:text-slate-200'"
            >
              Sign In
            </button>
            <button
              type="button"
              (click)="setAction('signup')"
              [class]="action() === 'signup'
                ? 'inline-flex items-center justify-center gap-1 rounded-lg py-2 text-xs font-bold transition cursor-pointer bg-slate-800 text-white'
                : 'inline-flex items-center justify-center gap-1 rounded-lg py-2 text-xs font-bold transition cursor-pointer text-slate-400 hover:text-slate-200'"
            >
              <lucide-icon [img]="UserPlusIcon" class="w-3.5 h-3.5"></lucide-icon>
              Create Account
            </button>
          </div>

          <form (ngSubmit)="submit()" class="space-y-3.5">
            @if (action() === 'signin' && role() === 'member') {
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1.5">Member Code or Phone</label>
                <div class="flex items-center gap-2.5 rounded-xl bg-slate-950 border border-slate-800 px-3.5 focus-within:border-emerald-500">
                  <lucide-icon [img]="UserIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                  <input
                    type="text"
                    [(ngModel)]="identifier"
                    name="identifier"
                    placeholder="GYM-1002 or +919820112233"
                    required
                    class="flex-1 min-w-0 bg-transparent py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1.5">Member PIN</label>
                <div class="flex items-center gap-2.5 rounded-xl bg-slate-950 border border-slate-800 px-3.5 focus-within:border-emerald-500">
                  <lucide-icon [img]="KeyRoundIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                  <input
                    type="password"
                    [(ngModel)]="pin"
                    name="pin"
                    placeholder="Default PIN: 1234"
                    required
                    class="flex-1 min-w-0 bg-transparent py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>
            }

            @if (action() === 'signin' && role() === 'staff') {
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1.5">Staff Email</label>
                <div class="flex items-center gap-2.5 rounded-xl bg-slate-950 border border-slate-800 px-3.5 focus-within:border-emerald-500">
                  <lucide-icon [img]="MailIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                  <input
                    type="email"
                    [(ngModel)]="email"
                    name="email"
                    required
                    class="flex-1 min-w-0 bg-transparent py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1.5">Password</label>
                <div class="flex items-center gap-2.5 rounded-xl bg-slate-950 border border-slate-800 px-3.5 focus-within:border-emerald-500">
                  <lucide-icon [img]="LockIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                  <input
                    type="password"
                    [(ngModel)]="password"
                    name="password"
                    required
                    class="flex-1 min-w-0 bg-transparent py-2.5 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>
            }

            @if (action() === 'signup' && role() === 'member') {
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1">Full Name *</label>
                <div class="flex items-center gap-2.5 rounded-xl bg-slate-950 border border-slate-800 px-3.5 focus-within:border-emerald-500">
                  <lucide-icon [img]="UserIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                  <input
                    required
                    [(ngModel)]="regName"
                    name="regName"
                    placeholder="e.g. Neha Singh"
                    class="flex-1 min-w-0 bg-transparent py-2 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                  />
                </div>
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                <div>
                  <label class="block text-xs font-medium text-slate-300 mb-1">Phone *</label>
                  <div class="flex items-center gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 focus-within:border-emerald-500">
                    <lucide-icon [img]="PhoneIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                    <input
                      required
                      [(ngModel)]="regPhone"
                      name="regPhone"
                      placeholder="+919876543211"
                      class="flex-1 min-w-0 bg-transparent py-2 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                    />
                  </div>
                </div>
                <div>
                  <label class="block text-xs font-medium text-slate-300 mb-1">Create PIN (4+ chars) *</label>
                  <div class="flex items-center gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 focus-within:border-emerald-500">
                    <lucide-icon [img]="KeyRoundIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                    <input
                      type="password"
                      required
                      minlength="4"
                      [(ngModel)]="regPin"
                      name="regPin"
                      placeholder="e.g. 4321"
                      class="flex-1 min-w-0 bg-transparent py-2 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                    />
                  </div>
                </div>
              </div>

              <div class="grid grid-cols-1 sm:grid-cols-2 gap-2.5">
                <div>
                  <label class="block text-xs font-medium text-slate-300 mb-1">Email (optional)</label>
                  <input
                    type="email"
                    [(ngModel)]="regEmail"
                    name="regEmail"
                    placeholder="neha@example.com"
                    class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-sm text-white focus:outline-none focus:border-emerald-500"
                  />
                </div>
                <div>
                  <label class="block text-xs font-medium text-slate-300 mb-1">Fitness Goal</label>
                  <div class="flex items-center gap-2 rounded-xl bg-slate-950 border border-slate-800 px-3 focus-within:border-emerald-500">
                    <lucide-icon [img]="TargetIcon" class="w-4 h-4 text-slate-500 shrink-0"></lucide-icon>
                    <input
                      [(ngModel)]="regGoal"
                      name="regGoal"
                      class="flex-1 min-w-0 bg-transparent py-2 text-sm text-white placeholder:text-slate-500 focus:outline-none"
                    />
                  </div>
                </div>
              </div>

              @if (plans().length > 0) {
                <div>
                  <label class="block text-xs font-medium text-slate-300 mb-1">Membership Plan</label>
                  <select
                    [(ngModel)]="regPlanId"
                    name="regPlanId"
                    class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3 py-2 text-sm text-white"
                  >
                    @for (p of plans(); track p.id) {
                      <option [ngValue]="p.id">{{ p.name }} ({{ p.duration_days }}d - ₹{{ p.price }})</option>
                    }
                  </select>
                </div>
              }

              <label class="inline-flex items-center gap-2 text-xs text-slate-300 cursor-pointer">
                <input type="checkbox" [(ngModel)]="regOptIn" name="regOptIn" class="rounded accent-emerald-500" />
                Receive daily motivation &amp; renewal reminders on WhatsApp
              </label>
            }

            @if (action() === 'signup' && role() === 'staff') {
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1">Coach / Staff Name *</label>
                <input
                  required
                  [(ngModel)]="staffRegName"
                  name="staffRegName"
                  placeholder="Coach Ankit"
                  class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2 text-sm text-white"
                />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1">Staff Email *</label>
                <input
                  type="email"
                  required
                  [(ngModel)]="staffRegEmail"
                  name="staffRegEmail"
                  placeholder="ankit@ironpulse.fit"
                  class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2 text-sm text-white"
                />
              </div>
              <div>
                <label class="block text-xs font-medium text-slate-300 mb-1">Password (6+ chars) *</label>
                <input
                  type="password"
                  required
                  minlength="6"
                  [(ngModel)]="staffRegPassword"
                  name="staffRegPassword"
                  placeholder="Create strong password"
                  class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2 text-sm text-white"
                />
              </div>
            }

            @if (error()) {
              <div class="rounded-xl bg-rose-500/10 border border-rose-500/30 px-3 py-2 text-xs text-rose-300">
                {{ error() }}
              </div>
            }

            <button
              type="submit"
              [disabled]="loading()"
              class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 disabled:opacity-50 text-slate-950 font-bold py-3 text-sm transition cursor-pointer"
            >
              {{ submitLabel() }}
            </button>
          </form>

          <div class="relative flex items-center py-1">
            <div class="flex-grow border-t border-slate-800"></div>
            <span class="shrink mx-3 text-[11px] uppercase tracking-wider text-slate-500">Or continue with OAuth2</span>
            <div class="flex-grow border-t border-slate-800"></div>
          </div>

          <div class="grid grid-cols-2 gap-2.5">
            <button
              type="button"
              (click)="handleOAuth('google')"
              class="inline-flex items-center justify-center gap-2 rounded-xl bg-slate-950 hover:bg-slate-800 border border-slate-800 py-2.5 px-3 text-xs font-semibold text-white transition cursor-pointer"
            >
              <lucide-icon [img]="ShieldCheckIcon" class="w-4 h-4 text-sky-400"></lucide-icon>
              Google
            </button>
            <button
              type="button"
              (click)="handleOAuth('github')"
              class="inline-flex items-center justify-center gap-2 rounded-xl bg-slate-950 hover:bg-slate-800 border border-slate-800 py-2.5 px-3 text-xs font-semibold text-white transition cursor-pointer"
            >
              <lucide-icon [img]="ShieldCheckIcon" class="w-4 h-4 text-purple-400"></lucide-icon>
              GitHub
            </button>
          </div>

          @if (action() === 'signin') {
            <p class="text-[11px] text-center text-slate-500">
              @if (role() === 'member') {
                Demo Member: <span class="text-slate-300">GYM-1002</span> • PIN: <span class="text-slate-300">1234</span>
              } @else {
                Default admin: <span class="text-slate-300">admin&#64;ironpulse.fit</span> / <span class="text-slate-300">admin123</span>
              }
            </p>
          }
        </div>

        <button
          type="button"
          (click)="kioskOpen.set(true)"
          class="w-full flex items-center justify-center gap-2 rounded-2xl bg-slate-900 hover:bg-slate-800 border border-slate-800 py-3.5 text-sm font-semibold text-emerald-300 transition cursor-pointer"
        >
          <lucide-icon [img]="QrCodeIcon" class="w-4 h-4"></lucide-icon>
          Open Member Self Check-In Kiosk
        </button>
      </div>

      @if (sandboxProvider(); as sp) {
        <div class="fixed inset-0 z-50 flex items-end sm:items-center justify-center bg-slate-950/80 backdrop-blur-sm p-0 sm:p-4">
          <div class="w-full sm:max-w-md rounded-t-3xl sm:rounded-2xl bg-slate-900 border border-slate-800 p-6 space-y-4">
            <div class="flex items-center justify-between">
              <div>
                <h2 class="text-base font-extrabold text-white capitalize">
                  {{ sp }} OAuth2 ({{ role() === 'member' ? 'Member' : 'Staff' }})
                </h2>
                <p class="text-xs text-slate-400">
                  Local OAuth2 sandbox — configure real Client ID/Secret in Admin Settings
                </p>
              </div>
              <button type="button" (click)="sandboxProvider.set(null)" class="p-2 rounded-lg text-slate-400 hover:text-white">
                <lucide-icon [img]="XIcon" class="w-5 h-5"></lucide-icon>
              </button>
            </div>
            <form (ngSubmit)="submitSandboxOAuth()" class="space-y-3">
              <div>
                <label class="block text-xs text-slate-400 mb-1">Account Name</label>
                <input required [(ngModel)]="sandboxName" name="sandboxName" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <div>
                <label class="block text-xs text-slate-400 mb-1">OAuth2 Email</label>
                <input type="email" required [(ngModel)]="sandboxEmail" name="sandboxEmail" class="w-full rounded-xl bg-slate-950 border border-slate-800 px-3.5 py-2.5 text-sm text-white" />
              </div>
              <button
                type="submit"
                [disabled]="loading()"
                class="w-full rounded-xl bg-emerald-500 hover:bg-emerald-400 text-slate-950 font-bold py-3 text-xs transition cursor-pointer"
              >
                {{ loading() ? 'Signing in...' : 'Continue with ' + (sp === 'google' ? 'Google' : 'GitHub') + ' (Sandbox)' }}
              </button>
            </form>
          </div>
        </div>
      }

      <app-kiosk-modal [open]="kioskOpen()" (closed)="kioskOpen.set(false)"></app-kiosk-modal>
    </div>
  `,
})
export class LoginPageComponent implements OnInit {
  private readonly authApi = inject(AuthApiService);
  private readonly publicApi = inject(PublicApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  readonly initialError = input<string | null>(null);
  readonly loggedIn = output<AuthUser>();

  readonly DumbbellIcon = Dumbbell;
  readonly UserIcon = User;
  readonly UsersIcon = Users;
  readonly UserPlusIcon = UserPlus;
  readonly KeyRoundIcon = KeyRound;
  readonly MailIcon = Mail;
  readonly LockIcon = Lock;
  readonly PhoneIcon = Phone;
  readonly TargetIcon = Target;
  readonly ShieldCheckIcon = ShieldCheck;
  readonly QrCodeIcon = QrCode;
  readonly XIcon = X;

  readonly role = signal<'member' | 'staff'>('member');
  readonly action = signal<'signin' | 'signup'>('signin');
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  readonly kioskOpen = signal(false);
  readonly plans = signal<Array<Pick<Plan, 'id' | 'name' | 'duration_days' | 'price' | 'description'>>>([]);
  readonly oauthStatus = signal<OAuthProvidersStatus>({
    google: { configured: false },
    github: { configured: false },
  });
  readonly sandboxProvider = signal<'google' | 'github' | null>(null);

  identifier = 'GYM-1002';
  pin = '1234';
  email = 'admin@ironpulse.fit';
  password = 'admin123';

  regName = '';
  regPhone = '';
  regEmail = '';
  regPin = '';
  regGoal = 'Strength & Fitness';
  regPlanId = 1;
  regOptIn = true;

  staffRegName = '';
  staffRegEmail = '';
  staffRegPassword = '';

  sandboxName = '';
  sandboxEmail = '';

  ngOnInit() {
    this.error.set(this.initialError() ?? this.auth.authError());
    this.authApi.getOAuthProviders().then((s) => this.oauthStatus.set(s)).catch(() => {});
    this.publicApi.getPublicPlans().then((res) => {
      this.plans.set(res.plans);
      if (res.plans.length > 0) this.regPlanId = res.plans[0].id;
    }).catch(() => {});
  }

  setRole(r: 'member' | 'staff') {
    this.role.set(r);
    this.error.set(null);
  }

  setAction(a: 'signin' | 'signup') {
    this.action.set(a);
    this.error.set(null);
  }

  submitLabel(): string {
    if (this.loading()) return 'Please wait...';
    if (this.action() === 'signin') {
      return this.role() === 'member' ? 'Sign In to Member App' : 'Sign In to Dashboard';
    }
    return this.role() === 'member' ? 'Register & Open Member App' : 'Register Staff Account';
  }

  async submit() {
    this.loading.set(true);
    this.error.set(null);
    try {
      const res =
        this.action() === 'signin'
          ? this.role() === 'member'
            ? await this.authApi.memberLogin(this.identifier, this.pin)
            : await this.authApi.login(this.email, this.password)
          : this.role() === 'member'
            ? await this.authApi.registerMember({
                full_name: this.regName,
                phone: this.regPhone,
                email: this.regEmail,
                pin: this.regPin,
                goal: this.regGoal,
                plan_id: this.regPlanId,
                whatsapp_opt_in: this.regOptIn,
              })
            : await this.authApi.registerStaff({
                name: this.staffRegName,
                email: this.staffRegEmail,
                password: this.staffRegPassword,
              });
      setStoredToken(res.token);
      this.auth.setAuthenticatedUser(res.user);
      this.loggedIn.emit(res.user);
      void this.router.navigate([this.auth.defaultRouteForUser(res.user)]);
    } catch (err) {
      this.error.set(err instanceof Error ? err.message : 'Authentication failed');
    } finally {
      this.loading.set(false);
    }
  }

  handleOAuth(provider: 'google' | 'github') {
    this.error.set(null);
    if (this.oauthStatus()[provider].configured) {
      window.location.href = this.authApi.getOAuthLoginUrl(
        provider,
        this.role(),
        window.location.origin
      );
      return;
    }
    this.sandboxProvider.set(provider);
    this.sandboxName = this.role() === 'member' ? 'Maya Rao' : 'Coach Sam';
    this.sandboxEmail = this.role() === 'member' ? 'maya@example.com' : 'sam@ironpulse.fit';
  }

  async submitSandboxOAuth() {
    const provider = this.sandboxProvider();
    if (!provider) return;
    this.loading.set(true);
    this.error.set(null);
    try {
      const res = await this.authApi.oauthSandboxLogin({
        provider,
        role: this.role(),
        email: this.sandboxEmail,
        name: this.sandboxName,
      });
      setStoredToken(res.token);
      this.sandboxProvider.set(null);
      this.auth.setAuthenticatedUser(res.user);
      this.loggedIn.emit(res.user);
      void this.router.navigate([this.auth.defaultRouteForUser(res.user)]);
    } catch (err) {
      this.error.set(err instanceof Error ? err.message : 'OAuth2 login failed');
    } finally {
      this.loading.set(false);
    }
  }
}
