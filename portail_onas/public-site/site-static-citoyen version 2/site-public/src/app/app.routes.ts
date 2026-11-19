import { Routes } from '@angular/router';
import { MainLayoutComponent } from './core/layout/main-layout.component';

export const appRoutes: Routes = [
    {
        path: '',
        component: MainLayoutComponent,
        children: [
            {
                path: '',
                loadComponent: () => import('./features/landing/landing-page.component').then((m) => m.LandingPageComponent)
            }
        ]
    },
    { path: '**', redirectTo: '' }
];
