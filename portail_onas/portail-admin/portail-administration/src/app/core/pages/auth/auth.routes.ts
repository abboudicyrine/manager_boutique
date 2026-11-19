import { Routes } from '@angular/router';
import { Error } from './error/error';
import { Login } from './login/login';
import { ForgotPassword } from './forgot-password/forgot-password';
import { ResetPassword } from './reset-password/reset-password';
import { Access } from './access/access';


export default [
    { path: '', pathMatch: 'full', redirectTo: 'login' },
    { path: 'access', component: Access },
    { path: 'error', component: Error },
    { path: 'login', component: Login },
    { path: 'signup', redirectTo: 'login' },
    { path: 'forgot-password', component: ForgotPassword },
    { path: 'reset-password', component: ResetPassword },

] as Routes;
