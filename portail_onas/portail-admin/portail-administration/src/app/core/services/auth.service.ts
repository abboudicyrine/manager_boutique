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

    login(credentials: Utilisateur): Observable<any> {
        const payload = {
            Login: credentials.login,
            Password: credentials.mdp
        };
        return this.http.post<any>(`${environment.endPoint}/Authentification`, payload).pipe(
            tap((response) => {
                if (response && response.token) {
                    const admin = response.administrateur || response.Administrateur;
                    const authUser: Utilisateur = {
                        login: admin?.login || admin?.Login || credentials.login,
                        name: admin?.userName || admin?.UserName || credentials.login,
                        listRole: (admin?.roles || admin?.Roles || []).map((r: string) => ({ role: r }))
                    };
                    this.authStore.setSession(response.token, authUser);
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

    logout(): void {
        this.authStore.logout();
    }
}
