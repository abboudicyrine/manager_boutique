import { Routes } from '@angular/router';
import { AppLayout } from './core/layout/component/app.layout';
import { Landing } from './core/pages/landing/landing';
import { NotFound } from './core/pages/notfound/notfound';
import { Auth } from './core/pages/auth/auth';
import { authGuard } from './core/guards/auth.guards';
import { UnderConstructionComponent } from './shared/components/under-construction.component';


export const appRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'auth' },
    {
        path: '',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            {
                path: 'dashboard',
                loadComponent: () => import('./features/dashboard/dashboard').then(m => m.Dashboard)
            },
            {
                path: 'citoyens',
                loadComponent: () => import('./features/citoyens/citoyens.component').then(m => m.CitoyensComponent)
            },
            {
                path: 'citoyens/:id',
                loadComponent: () => import('./features/citoyens/citoyen-detail.component').then(m => m.CitoyenDetailComponent)
            },
            { path: 'utilisateurs', redirectTo: 'administrateurs', pathMatch: 'full' },
            { path: 'utilisateurs/:id', redirectTo: 'administrateurs/:id', pathMatch: 'full' },
            {
                path: 'administrateurs',
                loadComponent: () => import('./features/administrateurs/administrateurs.component').then(m => m.AdministrateursComponent)
            },
            {
                path: 'administrateurs/nouveau',
                loadComponent: () => import('./features/administrateurs/administrateur-create.component').then(m => m.AdministrateurCreateComponent)
            },
            {
                path: 'administrateurs/:id/modifier',
                loadComponent: () => import('./features/administrateurs/administrateur-create.component').then(m => m.AdministrateurCreateComponent)
            },
            {
                path: 'administrateurs/:id',
                loadComponent: () => import('./features/administrateurs/administrateur-detail.component').then(m => m.AdministrateurDetailComponent)
            },
            { path: 'demandes-branchement', redirectTo: 'gestion-branchements', pathMatch: 'full' },
            {
                path: 'gestion-branchements',
                loadComponent: () => import('./features/demandes-branchement/demandes-branchement.component').then(m => m.DemandesBranchementComponent)
            },
            {
                path: 'gestion-branchements/:id',
                loadComponent: () => import('./features/demandes-branchement/branchement-detail.component').then(m => m.BranchementDetailComponent)
            },
            {
                path: 'pieces-jointes',
                loadComponent: () => import('./features/pieces-jointes/pieces-jointes.component').then(m => m.PiecesJointesComponent)
            },
            {
                path: 'paiements',
                loadComponent: () => import('./features/paiements/paiements.component').then(m => m.PaiementsComponent)
            },
            {
                path: 'notifications',
                loadComponent: () => import('./features/notifications/notifications.component').then(m => m.NotificationsComponent)
            },
            {
                path: 'parametres',
                loadComponent: () => import('./features/parametres/parametres').then(m => m.Parametres)
            },
            {
                path: 'supervision',
                loadComponent: () => import('./features/supervision/supervision.component').then(m => m.SupervisionComponent)
            },
            { path: 'pages', loadChildren: () => import('./core/pages/pages.routes') }
        ]
    },
    { path: 'landing', component: Landing },
    { path: 'notfound', component: NotFound },
    { path: 'under-construction', component: UnderConstructionComponent },
    {
        path: 'auth',
        component: Auth,
        loadChildren: () => import('./core/pages/auth/auth.routes')
    },
    {
        path: '**',
        loadComponent: () => import('./core/pages/notfound/notfound').then(m => m.NotFound)
    }
];
