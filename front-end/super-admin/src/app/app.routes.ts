import { Routes } from '@angular/router';
import { AppLayout } from './core/layout/component/app.layout';

export const routes: Routes = [
    {
        path: '',
        component: AppLayout,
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
