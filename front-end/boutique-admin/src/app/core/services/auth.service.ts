import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { LoginRequest, LoginResponse, UserMeResponse } from '../models';

/**
 * Authentication service for Boutique Admin application.
 * Follows strict V1 security rules:
 * - In-memory access token storage (no localStorage, no sessionStorage).
 * - On page refresh, user must log in again.
 * - Only ADMIN_BOUTIQUE accounts belonging to an active tenant are authorized.
 */
@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly router = inject(Router);

  // Strictly in-memory token and user state
  private readonly tokenSignal = signal<string | null>(null);
  private readonly userSignal = signal<UserMeResponse | null>(null);

  readonly accessToken = this.tokenSignal.asReadonly();
  readonly currentUser = this.userSignal.asReadonly();

  readonly isAuthenticated = computed(() => !!this.tokenSignal());
  readonly isAdminBoutique = computed(() => this.userSignal()?.role === 'ADMIN_BOUTIQUE');
  readonly tenantId = computed(() => this.userSignal()?.tenantId ?? null);

  /**
   * Authenticates with email and password against the backend API.
   */
  login(credentials: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>(`${environment.apiUrl}/auth/login`, credentials).pipe(
      tap((res) => {
        this.tokenSignal.set(res.accessToken);
        this.userSignal.set({
          id: res.userId,
          tenantId: res.tenantId,
          nomComplet: 'Admin Boutique',
          email: res.email,
          role: res.role,
          status: 'ACTIVE',
          languePreferee: res.preferredLanguage
        });
      })
    );
  }

  /**
   * Loads currently authenticated user profile from /api/auth/me.
   */
  fetchCurrentUser(): Observable<UserMeResponse> {
    return this.http.get<UserMeResponse>(`${environment.apiUrl}/auth/me`).pipe(
      tap((user) => this.userSignal.set(user))
    );
  }

  /**
   * Logs out: clears all in-memory state and redirects to login.
   */
  logout(): void {
    this.tokenSignal.set(null);
    this.userSignal.set(null);
    this.router.navigate(['/auth/login']);
  }
}
