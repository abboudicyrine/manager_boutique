import { Routes } from '@angular/router';
import { Error } from './error/error';
import { Login } from './login/login';
import { Signup } from './signup/signup';
import { ForgotPassword } from './forgot-password/forgot-password';
import { ResetPassword } from './reset-password/reset-password';
import { ResendValidation } from './resend-validation/resend-validation';
import { Access } from './access/access';


export default [
    { path: '', pathMatch: 'full', redirectTo: 'login' },
    { path: 'access', component: Access },
    { path: 'error', component: Error },
    { path: 'login', component: Login },
    { path: 'signup', component: Signup },
    { path: 'forgot-password', component: ForgotPassword },
    { path: 'reset-password', component: ResetPassword },
    { path: 'resend-validation', component: ResendValidation },

] as Routes;
