import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Utilisateur } from '../../../core/models/utilisateur.model';
import { NO_TOAST } from '../../../core/http/context-tokens';

@Injectable({ providedIn: 'root' })
export class UserService {
    private readonly http = inject(HttpClient);
    private readonly apiUrl = `${environment.endPoint}/utilisateur`;

    updateProfile(user: Utilisateur): Observable<any> {
        // According to legacy service: login = undefined to avoid changing it
        const payload = { ...user, login: undefined };
        return this.http.put(`${this.apiUrl}/modifierUser`, payload);
    }

    updatePassword(user: Utilisateur): Observable<any> {
        const payload = { ...user, login: undefined };
        return this.http.put(`${this.apiUrl}/modifmpd`, payload, {
            context: new HttpContext().set(NO_TOAST, true)
        });
    }

    refreshUser(): Observable<Utilisateur> {
        return this.http.get<Utilisateur>(`${this.apiUrl}/refreshaccueil`);
    }
}
