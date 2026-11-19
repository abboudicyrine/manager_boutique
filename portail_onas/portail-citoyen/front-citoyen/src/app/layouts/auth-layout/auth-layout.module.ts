import { NgModule } from '@angular/core';
import { RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { AuthLayoutRoutes } from './auth-layout.routing';
import { LoginComponent } from '../../pages/security/login/login.component';
import { RegisterComponent } from '../../pages/security/register/register.component';
import { NgxWebstorageModule } from 'ngx-webstorage';
import { ChangePasswordComponent } from 'src/app/pages/security/change-password/change-password.component';
import { ResendValidationComponent } from 'src/app/pages/security/resend-validation/resend-validation.component';
import { ForgetPasswordComponent } from 'src/app/pages/security/forget-password/forget-password.component';
import { TranslateLoader, TranslateModule } from '@ngx-translate/core';
import { HttpClient } from '@angular/common/http';
import { TranslateHttpLoader } from '@ngx-translate/http-loader';
import { StoreModule } from '@ngrx/store';
import { reducers } from 'src/app/store/reducers';
import { StoreDevtoolsModule } from '@ngrx/store-devtools';
import { environment } from 'src/environments/environment';
import { EffectsModule } from '@ngrx/effects';
import { NgSelectModule } from '@ng-select/ng-select';
import { MatIconModule } from '@angular/material/icon';
@NgModule({
  imports: [
    CommonModule,
    RouterModule.forChild(AuthLayoutRoutes),
    FormsModule,
    NgxWebstorageModule.forRoot(),
    StoreModule.forFeature('accueil', reducers),
    EffectsModule.forRoot([]),
    NgSelectModule,
    MatIconModule,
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
    LoginComponent,
    RegisterComponent,
    ForgetPasswordComponent,
    ResendValidationComponent,
    ChangePasswordComponent,


  ]
})
export class AuthLayoutModule { }


export function httpLoaderFactory(http: HttpClient) {
  return new TranslateHttpLoader(http, './assets/i18n/', '.json');
}
