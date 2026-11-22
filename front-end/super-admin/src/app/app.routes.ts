import { Routes } from '@angular/router';
import { AppLayout } from './core/layout/component/app.layout';
import { authGuard } from './core/guards/auth.guard';

export const routes: Routes = [
    {
        path: 'auth/login',
        loadComponent: () => import('./features/auth/login.component').then((m) => m.LoginComponent)
    },
    {
        path: 'auth/access-denied',
        loadComponent: () => import('./features/auth/access-denied.component').then((m) => m.AccessDeniedComponent)
    },
    {
        path: '',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            { path: '', redirectTo: 'dashboard', pathMatch: 'full' },
            {
                path: 'dashboard',
                loadComponent: () => import('./features/dashboard/dashboard.component').then((m) => m.DashboardComponent)
            },
            {
                path: 'admin-boutiques',
                loadComponent: () => import('./features/admin-boutiques/admin-boutiques.component').then((m) => m.AdminBoutiquesComponent)
            },
            { path: 'boutiques', redirectTo: 'admin-boutiques', pathMatch: 'full' },
            {
                path: 'subscriptions',
                loadComponent: () => import('./features/subscriptions/subscriptions.component').then((m) => m.SubscriptionsComponent)
            },
            {
                path: 'settings',
                loadComponent: () => import('./features/settings/settings.component').then((m) => m.SettingsComponent)
            }
        ]
    },
    { path: '**', redirectTo: 'dashboard' }
];
