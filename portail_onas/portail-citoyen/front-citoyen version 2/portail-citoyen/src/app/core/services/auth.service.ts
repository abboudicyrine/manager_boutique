import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Utilisateur } from '../models/utilisateur.model';
import { AuthStore } from '../auth/auth.store';

@Injectable({ providedIn: 'root' })
export class AuthService {
    private readonly http = inject(HttpClient);
    private readonly authStore = inject(AuthStore);
    private readonly apiUrl = `${environment.endPoint}/utilisateur`;

    Validation(id: any): Observable<any> {
        return this.http.get(`${this.apiUrl}/validation/${id}`);
    }

    login(credentials: Utilisateur, rememberMe: boolean = false): Observable<any> {
        return this.http.post<any>(`${this.apiUrl}/auth`, credentials).pipe(
            tap((response) => {
                // In Phase 2, we will map this to match the actual API response
                if (response && response.token) {
                    this.authStore.setSession(response.token, response.user, rememberMe);
                }
            })
        );
    }

    register(utilisateur: Utilisateur): Observable<any> {
        return this.http.post(`${this.apiUrl}`, utilisateur);
    }

    forgotPassword(utilisateur: Utilisateur): Observable<any> {
        return this.http.post(`${this.apiUrl}/mdpoublie`, utilisateur);
    }

    resetPassword(utilisateur: Utilisateur): Observable<any> {
        return this.http.post(`${this.apiUrl}/changempd`, utilisateur);
    }

    resendValidationEmail(utilisateur: Utilisateur): Observable<any> {
        return this.http.post(`${this.apiUrl}/reenvoimailvalid`, utilisateur);
    }

    logout(): void {
        this.authStore.logout();
    }
}
