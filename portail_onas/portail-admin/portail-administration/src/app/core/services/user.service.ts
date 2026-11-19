import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpContext } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Utilisateur } from '../models/utilisateur.model';
import { SKIP_LOADER } from '../http/context-tokens';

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
        return this.http.put(`${this.apiUrl}/modifmpd`, payload);
    }

    refreshUser(): Observable<Utilisateur> {
        return this.http.get<Utilisateur>(`${this.apiUrl}/refreshaccueil`);
    }

    getUsersBySearch(searchCriteria: any): Observable<any[]> {
        return this.http.post<any[]>(`${this.apiUrl}/getusersbysearch`, searchCriteria);
    }

    validateUser(initTraced: any): Observable<any> {
        return this.http.post<any>(`${this.apiUrl}/validation`, initTraced);
    }

    resetPassword(initTraced: any): Observable<any> {
        return this.http.post<any>(`${this.apiUrl}/reinitialiserpsw`, initTraced);
    }

    getListeSynch(deb: number, fin: number): Observable<any> {
        return this.http.get<any>(`${this.apiUrl}/getlistesynch/${deb}/${fin}`);
    }

    triggerSync(initSynchro: any): Observable<any> {
        return this.http.post<any>(`${this.apiUrl}/synchro`, initSynchro);
    }

    getUserById(id: string): Observable<any> {
        return this.http.get<any>(`${this.apiUrl}/getuserbyid/${id}`);
    }

    changerStatut(id: string | null | undefined, login: string, statut: string): Observable<boolean> {
        return this.http.post<boolean>(`${this.apiUrl}/changerstatut`, { id, login, statut });
    }
}
