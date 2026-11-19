import { Routes } from '@angular/router';
import { HistoriqueComponent } from 'src/app/pages/historique/historique.component';

import { DashboardComponent } from '../../pages/dashboard/dashboard.component';

export const AdminLayoutRoutes: Routes = [
  { path: 'dashboard', component: DashboardComponent },
  { path: 'histo/:id', component: HistoriqueComponent }
];
