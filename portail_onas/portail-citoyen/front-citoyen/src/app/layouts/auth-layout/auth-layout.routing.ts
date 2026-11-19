import { Routes } from '@angular/router';
import { ChangePasswordComponent } from 'src/app/pages/security/change-password/change-password.component';

import { LoginComponent } from '../../pages/security/login/login.component';
import { RegisterComponent } from '../../pages/security/register/register.component';

export const AuthLayoutRoutes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'changepw', component: ChangePasswordComponent },

];
