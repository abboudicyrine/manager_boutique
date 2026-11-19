import { Injectable, computed, signal, inject } from '@angular/core';
import { Router } from '@angular/router';
import { AuthUser } from './auth.models';
import { STORAGE_KEYS } from '../constants/storage.constants';

@Injectable({ providedIn: 'root' })
export class AuthStore {
  private readonly router = inject(Router);

  private readonly _token = signal<string | null>(sessionStorage.getItem(STORAGE_KEYS.TOKEN));
  private readonly _user = signal<AuthUser | null>(this.getUserFromStorage());

  readonly token = this._token.asReadonly();
  readonly user = this._user.asReadonly();
  readonly isAuthenticated = computed(() => !!this._token());

  private getUserFromStorage(): AuthUser | null {
    const data = sessionStorage.getItem(STORAGE_KEYS.USER);
    return data ? JSON.parse(data) : null;
  }

  setSession(token: string, user: AuthUser): void {
    this._token.set(token);
    this._user.set(user);
    
    sessionStorage.setItem(STORAGE_KEYS.TOKEN, token);
    sessionStorage.setItem(STORAGE_KEYS.LOGIN_HEADER, user.login || '');
    sessionStorage.setItem(STORAGE_KEYS.USER, JSON.stringify(user));
  }

  clearSession(): void {
    this._token.set(null);
    this._user.set(null);
    
    sessionStorage.removeItem(STORAGE_KEYS.TOKEN);
    sessionStorage.removeItem(STORAGE_KEYS.LOGIN_HEADER);
    sessionStorage.removeItem(STORAGE_KEYS.USER);
  }

  logout(redirectToLogin = true): void {
    this.clearSession();
    if (redirectToLogin) this.router.navigateByUrl('/auth/login');
  }
}
