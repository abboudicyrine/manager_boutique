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
                path: 'suppliers',
                loadComponent: () => import('./features/suppliers/suppliers.component').then((m) => m.SuppliersComponent)
            },
            {
                path: 'invoices',
                loadComponent: () => import('./features/invoices/invoices.component').then((m) => m.InvoicesComponent)
            },
            {
                path: 'payments',
                loadComponent: () => import('./features/payments/payments.component').then((m) => m.PaymentsComponent)
            },
            {
                path: 'settings',
                loadComponent: () => import('./features/settings/settings.component').then((m) => m.SettingsComponent)
            }
        ]
    },
    { path: '**', redirectTo: 'dashboard' }
];
