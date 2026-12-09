import { Routes } from '@angular/router';
import { guestGuard, roleGuard } from './guards/auth.guard';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: 'login',
  },
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign In — IronPulse Gym',
    loadComponent: () =>
      import('./pages/login-page.component').then((m) => m.LoginPageComponent),
  },
  {
    path: 'staff',
    canActivate: [roleGuard('staff')],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'dashboard',
      },
      {
        path: 'dashboard',
        title: 'Dashboard — IronPulse Gym',
        loadComponent: () =>
          import('./pages/staff/dashboard-page.component').then(
            (m) => m.DashboardPageComponent
          ),
      },
      {
        path: 'attendance',
        title: 'Check-In — IronPulse Gym',
        loadComponent: () =>
          import('./pages/staff/attendance-page.component').then(
            (m) => m.AttendancePageComponent
          ),
      },
      {
        path: 'members',
        title: 'Members — IronPulse Gym',
        loadComponent: () =>
          import('./pages/staff/members-page.component').then(
            (m) => m.MembersPageComponent
          ),
      },
      {
        path: 'automation',
        title: 'Alerts — IronPulse Gym',
        loadComponent: () =>
          import('./pages/staff/automation-page.component').then(
            (m) => m.AutomationPageComponent
          ),
      },
      {
        path: 'community',
        title: 'Community — IronPulse Gym',
        loadComponent: () =>
          import('./pages/staff/admin-community-page.component').then(
            (m) => m.AdminCommunityPageComponent
          ),
      },
      {
        path: 'settings',
        title: 'Settings — IronPulse Gym',
        loadComponent: () =>
          import('./pages/staff/settings-page.component').then(
            (m) => m.SettingsPageComponent
          ),
      },
    ],
  },
  {
    path: 'member',
    canActivate: [roleGuard('member')],
    children: [
      {
        path: '',
        pathMatch: 'full',
        redirectTo: 'home',
      },
      {
        path: 'home',
        title: 'Home — IronPulse Gym',
        loadComponent: () =>
          import('./pages/member/member-home-page.component').then(
            (m) => m.MemberHomePageComponent
          ),
      },
      {
        path: 'attendance',
        title: 'History — IronPulse Gym',
        loadComponent: () =>
          import('./pages/member/member-attendance-page.component').then(
            (m) => m.MemberAttendancePageComponent
          ),
      },
      {
        path: 'plans',
        title: 'Plans — IronPulse Gym',
        loadComponent: () =>
          import('./pages/member/member-plans-page.component').then(
            (m) => m.MemberPlansPageComponent
          ),
      },
      {
        path: 'community',
        title: 'Community — IronPulse Gym',
        loadComponent: () =>
          import('./pages/member/member-community-page.component').then(
            (m) => m.MemberCommunityPageComponent
          ),
      },
      {
        path: 'support',
        title: 'Support — IronPulse Gym',
        loadComponent: () =>
          import('./pages/member/member-support-page.component').then(
            (m) => m.MemberSupportPageComponent
          ),
      },
    ],
  },
  {
    path: '**',
    redirectTo: '',
  },
];
