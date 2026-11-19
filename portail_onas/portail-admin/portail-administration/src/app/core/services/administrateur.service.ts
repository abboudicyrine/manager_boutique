import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class AdministrateurService {
    private readonly http = inject(HttpClient);
    private readonly apiUrl = `${environment.endPoint}/Administrateur`;

    listAll(): Observable<any[]> {
        return this.http.post<any[]>(`${this.apiUrl}/listall`, {});
    }

    reinitialiserPsw(initTraced: any): Observable<any> {
        return this.http.post<any>(`${this.apiUrl}/reinitialiserpsw`, initTraced);
    }

    changerStatut(id: string | null | undefined, login: string, statut: string): Observable<boolean> {
        return this.http.post<boolean>(`${this.apiUrl}/changerstatut`, { id, login, statut });
    }

    create(admin: any): Observable<any> {
        return this.http.post<any>(`${this.apiUrl}/create`, admin);
    }

    update(id: string, admin: any): Observable<any> {
        return this.http.put<any>(`${this.apiUrl}/${id}`, admin);
    }

    delete(id: string): Observable<any> {
        return this.http.delete<any>(`${this.apiUrl}/${id}`);
    }
}
