import { BrowserAnimationsModule } from '@angular/platform-browser/animations'
import { NgModule } from '@angular/core'
import { FormsModule } from '@angular/forms'
import { HttpClient, HttpClientModule } from '@angular/common/http'
import { RouterModule } from '@angular/router'
import { AppComponent } from './app.component'
import { AdminLayoutComponent } from './layouts/admin-layout/admin-layout.component'
import { AuthLayoutComponent } from './layouts/auth-layout/auth-layout.component'
import { NgbModule } from '@ng-bootstrap/ng-bootstrap'
import { AppRoutingModule } from './app.routing'
import { TranslateLoader, TranslateModule, TranslateService } from '@ngx-translate/core';
import { GravatarModule } from 'ngx-gravatar'
import { NgxWebstorageModule } from 'ngx-webstorage'
import { ToastrModule } from 'ngx-toastr'
import { NgxSpinnerModule } from 'ngx-spinner'
import { NgSelectModule } from '@ng-select/ng-select'
import { StoreModule } from '@ngrx/store'
import { EffectsModule } from '@ngrx/effects'
import { StoreDevtoolsModule } from '@ngrx/store-devtools'
import { environment } from '../environments/environment'
import { reducers } from './store/reducers';
import { MatIconModule } from '@angular/material/icon';
import { FooterComponent } from './components/footer/footer.component'
import { NavbarComponent } from './components/navbar/navbar.component'
import { TranslateHttpLoader } from '@ngx-translate/http-loader'

@NgModule({
  imports: [
    BrowserAnimationsModule,
    FormsModule,
    HttpClientModule,
    NgbModule,
    RouterModule,
    AppRoutingModule,
    GravatarModule,
    MatIconModule,
    TranslateModule.forRoot({

      loader: {
        provide: TranslateLoader,
        useFactory: httpLoaderFactory,
        deps: [HttpClient]
      }
    }),
    NgxWebstorageModule.forRoot(),
    ToastrModule.forRoot({ maxOpened: 1 }),
    NgxSpinnerModule,
    NgSelectModule,
    StoreModule.forRoot({ accueil: reducers }),
    EffectsModule.forRoot([]),
    StoreDevtoolsModule.instrument({
      maxAge: 25,
      logOnly: environment.production,
      autoPause: true
    }),
  ],
  declarations: [
    AppComponent,
    AdminLayoutComponent,
    AuthLayoutComponent,
    FooterComponent,
    NavbarComponent,

  ],
  exports: [
    TranslateModule,
    HttpClientModule
  ],
  providers: [TranslateService], // Add TranslateService to providers
  bootstrap: [AppComponent],
})
export class AppModule { }
export function httpLoaderFactory(http: HttpClient) {
  return new TranslateHttpLoader(http, './assets/i18n/', '.json');
}
