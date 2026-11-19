import { NgModule } from '@angular/core';
import { HttpClient, HttpClientModule } from '@angular/common/http';
import { RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule } from '@angular/forms';

import { ClipboardModule } from 'ngx-clipboard';

import { AdminLayoutRoutes } from './admin-layout.routing';
import { DashboardComponent } from '../../pages/dashboard/dashboard.component';
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';
import { StatsComponent } from 'src/app/pages/stats/stats.component';
import { PoliceComponent } from 'src/app/pages/police/police.component';
import { HistoriqueComponent } from 'src/app/pages/historique/historique.component';
import { ReclamationComponent } from 'src/app/pages/reclamation/reclamation.component';
import { NgSelectModule } from '@ng-select/ng-select';
import { TranslateLoader, TranslateModule } from '@ngx-translate/core';
import { TranslateHttpLoader } from '@ngx-translate/http-loader';
import { StoreModule } from '@ngrx/store';
import { reducers } from 'src/app/store/reducers';
import { StoreDevtoolsModule } from '@ngrx/store-devtools';
import { environment } from 'src/environments/environment';
import { ImpayeesComponent } from 'src/app/pages/stats/impayees/impayees.component';
import { NotificationComponent } from 'src/app/pages/stats/notification/notification.component';
import { ReclamencoursComponent } from 'src/app/pages/stats/reclamencours/reclamencours.component';
import { ReclamrejetesComponent } from 'src/app/pages/stats/reclamrejetes/reclamrejetes.component';
import { MatIconModule } from '@angular/material/icon';
import { MatPaginatorModule } from '@angular/material/paginator';
import { MatTableModule } from '@angular/material/table';

@NgModule({
  imports: [
    CommonModule,
    RouterModule.forChild(AdminLayoutRoutes),
    FormsModule,
    HttpClientModule,
    NgbModule,
    ClipboardModule,
    NgSelectModule,
    MatIconModule,
    MatTableModule,
    MatPaginatorModule,
    StoreModule.forFeature('accueil', reducers),
    StoreDevtoolsModule.instrument({
      maxAge: 25,
      logOnly: environment.production,
      autoPause: true
    }),
    TranslateModule.forChild({
      defaultLanguage: 'fr',
      loader: {
        provide: TranslateLoader,
        useFactory: httpLoaderFactory,
        deps: [HttpClient]
      }
    })
  ],
  declarations: [
    DashboardComponent,
    StatsComponent,
    PoliceComponent,
    HistoriqueComponent,
    ReclamationComponent,
    ImpayeesComponent,
    NotificationComponent,
    ReclamencoursComponent,
    ReclamrejetesComponent
  ]
})

export class AdminLayoutModule { }

export function httpLoaderFactory(http: HttpClient) {
  return new TranslateHttpLoader(http, './assets/i18n/', '.json');
}
