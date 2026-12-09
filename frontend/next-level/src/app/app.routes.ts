import { Routes } from '@angular/router';

import { authGuard, guestGuard } from './core/auth.guards';
import { Shell } from './shell/shell';

export const routes: Routes = [
  {
    path: 'login',
    canActivate: [guestGuard],
    title: 'Sign in | Next Level',
    loadComponent: () => import('./features/auth/login-page').then((m) => m.LoginPage),
  },
  {
    // Full screen, outside the shell: the questionnaire right after sign-up.
    path: 'welcome',
    canActivate: [authGuard],
    title: 'Welcome | Next Level',
    loadComponent: () => import('./features/welcome/welcome-page').then((m) => m.WelcomePage),
  },
  {
    // The rule book and the contract: after the questionnaire, and again when a contract ends.
    path: 'pact',
    canActivate: [authGuard],
    title: 'Rule book | Next Level',
    loadComponent: () => import('./features/pact/pact-page').then((m) => m.PactPage),
  },
  {
    path: '',
    component: Shell,
    canActivate: [authGuard],
    children: [
      {
        path: '',
        title: 'Today | Next Level',
        loadComponent: () => import('./features/dashboard/dashboard-page').then((m) => m.DashboardPage),
      },
      {
        path: 'trials',
        title: 'Trials | Next Level',
        loadComponent: () => import('./features/trials/trials-page').then((m) => m.TrialsPage),
      },
      {
        path: 'quests',
        title: 'Quests | Next Level',
        loadComponent: () => import('./features/quests/quests-page').then((m) => m.QuestsPage),
      },
      {
        path: 'history',
        title: 'History | Next Level',
        loadComponent: () => import('./features/history/history-page').then((m) => m.HistoryPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
