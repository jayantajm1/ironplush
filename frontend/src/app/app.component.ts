import { Component, OnInit, inject, signal } from '@angular/core';
import {
  Activity,
  BellRing,
  CalendarCheck,
  Dumbbell,
  HelpCircle,
  Home,
  LayoutDashboard,
  LogOut,
  QrCode,
  Settings,
  UserCheck,
  Users,
  Utensils,
  LucideAngularModule,
} from 'lucide-angular';
import { ApiService, getStoredToken, setStoredToken } from './services/api.service';
import type { AuthUser } from './models/gym.models';
import { KioskModalComponent } from './components/kiosk-modal.component';
import { LoginPageComponent } from './pages/login-page.component';
import { DashboardPageComponent } from './pages/staff/dashboard-page.component';
import { AttendancePageComponent } from './pages/staff/attendance-page.component';
import { MembersPageComponent } from './pages/staff/members-page.component';
import { AdminHistoryPageComponent } from './pages/staff/admin-history-page.component';
import { AutomationPageComponent } from './pages/staff/automation-page.component';
import { SettingsPageComponent } from './pages/staff/settings-page.component';
import { MemberHomePageComponent } from './pages/member/member-home-page.component';
import { MemberAttendancePageComponent, type MemberHistorySection } from './pages/member/member-attendance-page.component';
import { MemberPlansPageComponent } from './pages/member/member-plans-page.component';
import { MemberCommunityPageComponent } from './pages/member/member-community-page.component';
import { MemberSupportPageComponent } from './pages/member/member-support-page.component';

type StaffTabId = 'dashboard' | 'attendance' | 'members' | 'history' | 'automation' | 'settings';
type MemberTabId = 'home' | 'attendance' | 'plans' | 'community' | 'support';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    LucideAngularModule,
    KioskModalComponent,
    LoginPageComponent,
    DashboardPageComponent,
    AttendancePageComponent,
    MembersPageComponent,
    AdminHistoryPageComponent,
    AutomationPageComponent,
    SettingsPageComponent,
    MemberHomePageComponent,
    MemberAttendancePageComponent,
    MemberPlansPageComponent,
    MemberCommunityPageComponent,
    MemberSupportPageComponent,
  ],
  template: `
    @if (checkingAuth()) {
      <div class="min-h-screen bg-slate-950 flex items-center justify-center text-sm text-slate-400">
        Loading IronPulse Gym...
      </div>
    } @else if (!user()) {
      <app-login-page [initialError]="authError()" (loggedIn)="user.set($event)"></app-login-page>
    } @else {
      <div class="min-h-screen w-full overflow-x-hidden bg-slate-950 text-slate-100 pb-24 md:pb-8">
        <header class="sticky top-0 z-30 border-b border-slate-800/80 bg-slate-950/90 backdrop-blur-md">
          <div class="max-w-7xl mx-auto px-4 sm:px-6 h-14 flex items-center justify-between gap-3">
            <div class="flex items-center gap-2.5 min-w-0 flex-1">
              <div class="w-9 h-9 shrink-0 rounded-xl bg-gradient-to-br from-emerald-400 to-teal-600 flex items-center justify-center shadow-md shadow-emerald-500/20">
                <lucide-icon [img]="DumbbellIcon" class="w-5 h-5 text-slate-950"></lucide-icon>
              </div>
              <div class="min-w-0">
                <span class="font-extrabold text-sm sm:text-base tracking-tight text-white block leading-tight">
                  IronPulse
                </span>
                <span class="text-[10px] text-emerald-400 font-semibold block truncate">
                  {{ isMember() ? user()!.name + ' (' + (user()!.memberCode || 'Member') + ')' : 'Mobile Gym Control' }}
                </span>
              </div>
            </div>

            <nav class="hidden md:flex items-center gap-1 bg-slate-900/90 border border-slate-800 rounded-xl p-1">
              @if (isMember()) {
                @for (item of memberNav; track item.id) {
                  <button
                    type="button"
                    (click)="memberTab.set(item.id)"
                    [class]="memberTab() === item.id
                      ? 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
                      : 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-300 hover:text-white hover:bg-slate-800'"
                  >
                    <lucide-icon [img]="item.icon" class="w-3.5 h-3.5"></lucide-icon>
                    {{ item.label }}
                  </button>
                }
              } @else {
                @for (item of staffNav; track item.id) {
                  <button
                    type="button"
                    (click)="staffTab.set(item.id)"
                    [class]="staffTab() === item.id
                      ? 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
                      : 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-300 hover:text-white hover:bg-slate-800'"
                  >
                    <lucide-icon [img]="item.icon" class="w-3.5 h-3.5"></lucide-icon>
                    {{ item.label }}
                  </button>
                }
              }
            </nav>

            <div class="flex items-center gap-2 shrink-0">
              @if (!isMember()) {
                <button
                  type="button"
                  (click)="kioskOpen.set(true)"
                  class="inline-flex items-center gap-1.5 rounded-xl bg-slate-900 hover:bg-slate-800 border border-slate-800 px-3 py-2 text-xs font-semibold text-emerald-300 transition cursor-pointer"
                >
                  <lucide-icon [img]="QrCodeIcon" class="w-4 h-4"></lucide-icon>
                  <span class="hidden sm:inline">Kiosk</span>
                </button>
              }
              <button
                type="button"
                (click)="logout()"
                class="inline-flex items-center gap-1 rounded-xl bg-slate-900 hover:bg-slate-800 border border-slate-800 px-2.5 py-2 text-xs text-slate-300 hover:text-white transition cursor-pointer"
                [title]="'Sign out (' + user()!.name + ')'"
                aria-label="Sign out"
              >
                <lucide-icon [img]="LogOutIcon" class="w-4 h-4"></lucide-icon>
              </button>
            </div>
          </div>
        </header>

        @if (toast(); as t) {
          <div class="fixed top-16 left-1/2 -translate-x-1/2 z-50 w-[92%] max-w-md">
            <div
              [class]="t.type === 'error'
                ? 'rounded-xl px-4 py-3 text-xs sm:text-sm font-semibold shadow-xl border bg-rose-950/95 border-rose-500/50 text-rose-200'
                : 'rounded-xl px-4 py-3 text-xs sm:text-sm font-semibold shadow-xl border bg-emerald-950/95 border-emerald-500/50 text-emerald-200'"
            >
              {{ t.message }}
            </div>
          </div>
        }

        <main class="max-w-7xl mx-auto px-4 py-5">
          @if (isMember()) {
            @if (memberTab() === 'home') {
              <app-member-home-page (navigate)="memberTab.set($event)" (openHistory)="goToMemberHistory($event)" (toast)="showToast($event)"></app-member-home-page>
            } @else if (memberTab() === 'attendance') {
              <app-member-attendance-page [initialSection]="memberHistorySection()" (toast)="showToast($event)"></app-member-attendance-page>
            } @else if (memberTab() === 'plans') {
              <app-member-plans-page (openHistory)="goToMemberHistory($event)" (toast)="showToast($event)"></app-member-plans-page>
            } @else if (memberTab() === 'community') {
              <app-member-community-page (toast)="showToast($event)"></app-member-community-page>
            } @else if (memberTab() === 'support') {
              <app-member-support-page (toast)="showToast($event)"></app-member-support-page>
            }
          } @else {
            @if (staffTab() === 'dashboard') {
              <app-dashboard-page (navigate)="staffTab.set($event)" (toast)="showToast($event)"></app-dashboard-page>
            } @else if (staffTab() === 'attendance') {
              <app-attendance-page (toast)="showToast($event)"></app-attendance-page>
            } @else if (staffTab() === 'members') {
              <app-members-page (toast)="showToast($event)"></app-members-page>
            } @else if (staffTab() === 'history') {
              <app-admin-history-page (toast)="showToast($event)"></app-admin-history-page>
            } @else if (staffTab() === 'automation') {
              <app-automation-page (toast)="showToast($event)"></app-automation-page>
            } @else if (staffTab() === 'settings') {
              <app-settings-page (toast)="showToast($event)"></app-settings-page>
            }
          }
        </main>

        <nav
          aria-label="Mobile navigation"
          class="md:hidden fixed bottom-0 inset-x-0 z-40 border-t border-slate-800 bg-slate-950/95 backdrop-blur-lg px-2 pb-[env(safe-area-inset-bottom)]"
        >
          <div [class]="isMember() ? 'grid grid-cols-5 h-16' : 'grid grid-cols-6 h-16'">
            @if (isMember()) {
              @for (item of memberNav; track item.id) {
                <button
                  type="button"
                  (click)="memberTab.set(item.id)"
                  [class]="memberTab() === item.id
                    ? 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-emerald-400'
                    : 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-slate-400 hover:text-slate-200'"
                >
                  <lucide-icon [img]="item.icon" class="w-5 h-5 shrink-0"></lucide-icon>
                  <span class="truncate max-w-full">{{ item.label }}</span>
                </button>
              }
            } @else {
              @for (item of staffNav; track item.id) {
                <button
                  type="button"
                  (click)="staffTab.set(item.id)"
                  [class]="staffTab() === item.id
                    ? 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-emerald-400'
                    : 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-slate-400 hover:text-slate-200'"
                >
                  <lucide-icon [img]="item.icon" class="w-5 h-5 shrink-0"></lucide-icon>
                  <span class="truncate max-w-full">{{ item.label }}</span>
                </button>
              }
            }
          </div>
        </nav>

        @if (!isMember()) {
          <app-kiosk-modal
            [open]="kioskOpen()"
            (closed)="kioskOpen.set(false)"
            (checkedIn)="showToast({ message: 'Kiosk check-in recorded!' })"
          ></app-kiosk-modal>
        }
      </div>
    }
  `,
})
export class AppComponent implements OnInit {
  private readonly api = inject(ApiService);

  readonly DumbbellIcon = Dumbbell;
  readonly QrCodeIcon = QrCode;
  readonly LogOutIcon = LogOut;

  readonly staffNav: Array<{ id: StaffTabId; label: string; icon: typeof LayoutDashboard }> = [
    { id: 'dashboard', label: 'Home', icon: LayoutDashboard },
    { id: 'attendance', label: 'Check-In', icon: UserCheck },
    { id: 'members', label: 'Members', icon: Users },
    { id: 'history', label: 'History', icon: Activity },
    { id: 'automation', label: 'Alerts', icon: BellRing },
    { id: 'settings', label: 'Settings', icon: Settings },
  ];

  readonly memberNav: Array<{ id: MemberTabId; label: string; icon: typeof Home }> = [
    { id: 'home', label: 'Home', icon: Home },
    { id: 'attendance', label: 'History', icon: CalendarCheck },
    { id: 'plans', label: 'Plans', icon: Utensils },
    { id: 'community', label: 'Community', icon: Users },
    { id: 'support', label: 'Support', icon: HelpCircle },
  ];

  readonly user = signal<AuthUser | null>(null);
  readonly checkingAuth = signal(true);
  readonly authError = signal<string | null>(null);
  readonly staffTab = signal<StaffTabId>('dashboard');
  readonly memberTab = signal<MemberTabId>('home');
  readonly memberHistorySection = signal<MemberHistorySection>('workout');
  readonly kioskOpen = signal(false);
  readonly toast = signal<{ message: string; type?: 'success' | 'error' } | null>(null);

  private toastTimer?: ReturnType<typeof setTimeout>;

  isMember(): boolean {
    return this.user()?.role === 'member';
  }

  ngOnInit() {
    const hash = window.location.hash;
    if (hash.startsWith('#oauth_token=')) {
      const oauthToken = decodeURIComponent(hash.slice('#oauth_token='.length));
      setStoredToken(oauthToken);
      window.history.replaceState(null, '', window.location.pathname + window.location.search);
    } else if (hash.startsWith('#oauth_error=')) {
      this.authError.set(decodeURIComponent(hash.slice('#oauth_error='.length)));
      window.history.replaceState(null, '', window.location.pathname + window.location.search);
    }

    const token = getStoredToken();
    if (!token) {
      this.checkingAuth.set(false);
      return;
    }

    this.api.me()
      .then((res) => this.user.set(res.user))
      .catch(() => setStoredToken(null))
      .finally(() => this.checkingAuth.set(false));
  }

  goToMemberHistory(section: MemberHistorySection) {
    this.memberHistorySection.set(section);
    this.memberTab.set('attendance');
  }

  showToast(ev: { message: string; type?: 'success' | 'error' }) {
    this.toast.set(ev);
    if (this.toastTimer) clearTimeout(this.toastTimer);
    this.toastTimer = setTimeout(() => this.toast.set(null), 4000);
  }

  logout() {
    setStoredToken(null);
    this.user.set(null);
    this.staffTab.set('dashboard');
    this.memberTab.set('home');
  }
}
