import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import {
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
import { AuthService } from './services/auth.service';
import { ToastService } from './services/toast.service';
import { KioskModalComponent } from './components/kiosk-modal.component';

type StaffTabId = 'dashboard' | 'attendance' | 'members' | 'automation' | 'community' | 'settings';
type MemberTabId = 'home' | 'attendance' | 'plans' | 'community' | 'support';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    LucideAngularModule,
    KioskModalComponent,
  ],
  template: `
    @if (auth.checkingAuth()) {
      <div class="min-h-screen bg-slate-950 flex items-center justify-center text-sm text-slate-400">
        Loading IronPulse Gym...
      </div>
    } @else if (!auth.user()) {
      <router-outlet></router-outlet>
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
                  {{ auth.isMember() ? auth.user()!.name + ' (' + (auth.user()!.memberCode || 'Member') + ')' : 'Mobile Gym Control' }}
                </span>
              </div>
            </div>

            <nav class="hidden md:flex items-center gap-1 bg-slate-900/90 border border-slate-800 rounded-xl p-1">
              @if (auth.isMember()) {
                @for (item of memberNav; track item.id) {
                  <a
                    [routerLink]="item.route"
                    routerLinkActive
                    #rla="routerLinkActive"
                    [class]="rla.isActive
                      ? 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
                      : 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-300 hover:text-white hover:bg-slate-800'"
                  >
                    <lucide-icon [img]="item.icon" class="w-3.5 h-3.5"></lucide-icon>
                    {{ item.label }}
                  </a>
                }
              } @else {
                @for (item of staffNav; track item.id) {
                  <a
                    [routerLink]="item.route"
                    routerLinkActive
                    #rla="routerLinkActive"
                    [class]="rla.isActive
                      ? 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer bg-emerald-500 text-slate-950'
                      : 'inline-flex items-center gap-1.5 rounded-lg px-3 py-1.5 text-xs font-semibold transition cursor-pointer text-slate-300 hover:text-white hover:bg-slate-800'"
                  >
                    <lucide-icon [img]="item.icon" class="w-3.5 h-3.5"></lucide-icon>
                    {{ item.label }}
                  </a>
                }
              }
            </nav>

            <div class="flex items-center gap-2 shrink-0">
              @if (!auth.isMember()) {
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
                [title]="'Sign out (' + auth.user()!.name + ')'"
                aria-label="Sign out"
              >
                <lucide-icon [img]="LogOutIcon" class="w-4 h-4"></lucide-icon>
              </button>
            </div>
          </div>
        </header>

        @if (toastService.toast(); as t) {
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
          <router-outlet></router-outlet>
        </main>

        <nav
          aria-label="Mobile navigation"
          class="md:hidden fixed bottom-0 inset-x-0 z-40 border-t border-slate-800 bg-slate-950/95 backdrop-blur-lg px-2 pb-[env(safe-area-inset-bottom)]"
        >
          <div [class]="auth.isMember() ? 'grid grid-cols-5 h-16' : 'grid grid-cols-6 h-16'">
            @if (auth.isMember()) {
              @for (item of memberNav; track item.id) {
                <a
                  [routerLink]="item.route"
                  routerLinkActive
                  #rla="routerLinkActive"
                  [class]="rla.isActive
                    ? 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-emerald-400'
                    : 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-slate-400 hover:text-slate-200'"
                >
                  <lucide-icon [img]="item.icon" class="w-5 h-5 shrink-0"></lucide-icon>
                  <span class="truncate max-w-full">{{ item.label }}</span>
                </a>
              }
            } @else {
              @for (item of staffNav; track item.id) {
                <a
                  [routerLink]="item.route"
                  routerLinkActive
                  #rla="routerLinkActive"
                  [class]="rla.isActive
                    ? 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-emerald-400'
                    : 'flex flex-col items-center justify-center gap-1 px-1 min-w-0 text-[11px] leading-tight font-semibold transition cursor-pointer text-slate-400 hover:text-slate-200'"
                >
                  <lucide-icon [img]="item.icon" class="w-5 h-5 shrink-0"></lucide-icon>
                  <span class="truncate max-w-full">{{ item.label }}</span>
                </a>
              }
            }
          </div>
        </nav>

        @if (!auth.isMember()) {
          <app-kiosk-modal
            [open]="kioskOpen()"
            (closed)="kioskOpen.set(false)"
            (checkedIn)="toastService.show({ message: 'Kiosk check-in recorded!' })"
          ></app-kiosk-modal>
        }
      </div>
    }
  `,
})
export class AppComponent implements OnInit {
  readonly auth = inject(AuthService);
  readonly toastService = inject(ToastService);

  readonly DumbbellIcon = Dumbbell;
  readonly QrCodeIcon = QrCode;
  readonly LogOutIcon = LogOut;

  readonly staffNav: Array<{ id: StaffTabId; route: string; label: string; icon: typeof LayoutDashboard }> = [
    { id: 'dashboard', route: '/staff/dashboard', label: 'Home', icon: LayoutDashboard },
    { id: 'attendance', route: '/staff/attendance', label: 'Check-In', icon: UserCheck },
    { id: 'members', route: '/staff/members', label: 'Members', icon: Users },
    { id: 'automation', route: '/staff/automation', label: 'Alerts', icon: BellRing },
    { id: 'community', route: '/staff/community', label: 'Board', icon: Users },
    { id: 'settings', route: '/staff/settings', label: 'Settings', icon: Settings },
  ];

  readonly memberNav: Array<{ id: MemberTabId; route: string; label: string; icon: typeof Home }> = [
    { id: 'home', route: '/member/home', label: 'Home', icon: Home },
    { id: 'attendance', route: '/member/attendance', label: 'History', icon: CalendarCheck },
    { id: 'plans', route: '/member/plans', label: 'Plans', icon: Utensils },
    { id: 'community', route: '/member/community', label: 'Community', icon: Users },
    { id: 'support', route: '/member/support', label: 'Support', icon: HelpCircle },
  ];

  readonly kioskOpen = signal(false);

  ngOnInit() {
    void this.auth.init();
  }

  logout() {
    this.auth.logout();
  }
}
