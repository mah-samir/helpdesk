import { inject } from '@angular/core';
import { Router, Routes } from '@angular/router';
import { AuthService } from './core/auth/auth.service';
import {
  adminGuard,
  customerGuard,
  signedInGuard,
  signedOutGuard,
  staffGuard,
} from './core/auth/guards';

export const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    redirectTo: () => {
      const auth = inject(AuthService);
      return inject(Router).parseUrl(auth.isSignedIn() ? auth.homeUrl() : '/login');
    },
  },

  // Pages for people who aren't signed in.
  {
    path: '',
    loadComponent: () => import('./layout/public-layout').then((m) => m.PublicLayout),
    children: [
      {
        path: 'login',
        canActivate: [signedOutGuard],
        loadComponent: () => import('./features/auth/login').then((m) => m.LoginPage),
      },
      {
        path: 'register',
        canActivate: [signedOutGuard],
        loadComponent: () =>
          import('./features/auth/register-company').then((m) => m.RegisterCompanyPage),
      },
      {
        path: 'accept-invite',
        loadComponent: () =>
          import('./features/auth/accept-invite').then((m) => m.AcceptInvitePage),
      },
      {
        path: 'portal/:slug',
        canActivate: [signedOutGuard],
        loadComponent: () =>
          import('./features/portal/portal-entry').then((m) => m.PortalEntryPage),
      },
    ],
  },

  // The app itself, for everyone signed in. Menus and pages depend on the role.
  {
    path: '',
    canActivate: [signedInGuard],
    loadComponent: () => import('./layout/shell').then((m) => m.Shell),
    children: [
      {
        path: 'tickets',
        canActivate: [staffGuard],
        loadComponent: () =>
          import('./features/tickets/ticket-queue').then((m) => m.TicketQueuePage),
      },
      {
        path: 'my-tickets',
        canActivate: [customerGuard],
        loadComponent: () => import('./features/portal/my-tickets').then((m) => m.MyTicketsPage),
      },
      {
        path: 'tickets/new',
        loadComponent: () => import('./features/tickets/new-ticket').then((m) => m.NewTicketPage),
      },
      {
        path: 'tickets/:id',
        loadComponent: () =>
          import('./features/tickets/ticket-detail').then((m) => m.TicketDetailPage),
      },
      {
        path: 'dashboard',
        canActivate: [staffGuard],
        loadComponent: () => import('./features/dashboard/dashboard').then((m) => m.DashboardPage),
      },
      {
        path: 'team',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/team').then((m) => m.TeamPage),
      },
      {
        path: 'settings',
        canActivate: [adminGuard],
        loadComponent: () => import('./features/admin/settings').then((m) => m.SettingsPage),
      },
    ],
  },

  { path: '**', redirectTo: '' },
];
