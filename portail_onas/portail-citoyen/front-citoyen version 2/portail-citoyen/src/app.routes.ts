import { Routes } from '@angular/router';
import { AppLayout } from './app/core/layout/component/app.layout';
import { Landing } from './app/core/pages/landing/landing';
import { NotFound } from './app/core/pages/notfound/notfound';
import { Auth } from './app/core/pages/auth/auth';
import { authGuard } from './app/core/guards/auth.guards';

export const appRoutes: Routes = [
    { path: '', pathMatch: 'full', redirectTo: 'dashboard' },
    {
        path: '',
        component: AppLayout,
        canActivate: [authGuard],
        children: [
            {
                path: 'dashboard',
                loadComponent: () => import('./app/features/dashboard/dashboard').then(m => m.Dashboard)
            },
            {
                path: 'polices',
                children: [
                    {
                        path: '',
                        loadComponent: () => import('./app/features/polices/polices.component').then(m => m.PolicesComponent)
                    },
                    {
                        path: ':id/history',
                        loadComponent: () => import('./app/features/polices/components/historique.component').then(m => m.HistoriqueComponent)
                    }
                ]
            },
            {
                path: 'notifications',
                loadComponent: () => import('./app/features/notifications/components/notifications-branchement.component').then(m => m.NotificationsBranchementComponent)
            },
            {
                path: 'notifications-legacy',
                loadComponent: () => import('./app/features/notifications/notifications.component').then(m => m.NotificationsComponent)
            },
            {
                path: 'notifications-branchement',
                redirectTo: 'notifications',
                pathMatch: 'full'
            },
            {
                path: 'communications/:id',
                loadComponent: () => import('./app/features/communications/pages/communication-thread/communication-thread.component').then(m => m.CommunicationThreadComponent)
            },
            {
                path: 'factures',
                loadComponent: () => import('./app/features/factures/factures.component').then(m => m.FacturesComponent)
            },
            {
                path: 'reclamations',
                loadComponent: () => import('./app/features/reclamations/reclamations').then(m => m.Reclamations)
            },
            {
                path: 'branchement/nouvelle-demande',
                loadComponent: () => import('./app/features/branchement/demande-branchement').then(m => m.DemandeBranchementComponent)
            },
            {
                path: 'branchement/suivi',
                loadComponent: () => import('./app/features/branchement/suivi-demandes').then(m => m.SuiviDemandesComponent)
            },
            {
                path: 'branchement/paiement/:demandeId',
                loadComponent: () => import('./app/features/branchement/paiement-devis/components/paiement-devis-page.component').then(m => m.PaiementDevisPageComponent)
            },
            {
                path: 'branchement/paiement/success',
                loadComponent: () => import('./app/features/branchement/paiement-devis/pages/payment-success.component').then(m => m.PaymentSuccessComponent)
            },
            {
                path: 'branchement/paiement/failure',
                loadComponent: () => import('./app/features/branchement/paiement-devis/pages/payment-failure.component').then(m => m.PaymentFailureComponent)
            },
            {
                path: 'branchement/paiement/mock-smt-checkout',
                loadComponent: () => import('./app/features/branchement/paiement-devis/pages/mock-smt-checkout.component').then(m => m.MockSmtCheckoutComponent)
            },
            {
                path: 'profil',
                loadComponent: () => import('./app/features/profile/profile').then(m => m.Profile)
            },
            {
                path: 'parametres',
                loadComponent: () => import('./app/features/settings/settings').then(m => m.Settings)
            },
            {
                path: 'under-construction',
                loadComponent: () => import('./app/shared/components/under-construction/under-construction.component').then(m => m.UnderConstructionComponent)
            },
            { path: 'pages', loadChildren: () => import('./app/core/pages/pages.routes') }
        ]
    },
    { path: 'landing', component: Landing },
    { path: 'notfound', component: NotFound },
    { path: 'security/changepw', redirectTo: 'auth/reset-password' },
    { path: 'changepw', redirectTo: 'auth/reset-password' },
    { path: 'security/login', redirectTo: 'auth/login' },
    { path: 'login', redirectTo: 'auth/login' },
    {
        path: 'auth',
        component: Auth,
        loadChildren: () => import('./app/core/pages/auth/auth.routes')
    },
    {
        path: '**',
        loadComponent: () => import('./app/core/pages/notfound/notfound').then(m => m.NotFound)
    }
];
