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
