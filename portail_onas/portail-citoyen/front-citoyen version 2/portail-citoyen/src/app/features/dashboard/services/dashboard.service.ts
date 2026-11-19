import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Utilisateur } from '../../../core/models/utilisateur.model';

@Injectable({
  providedIn: 'root',
})
export class DashboardService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/utilisateur`;

  refreshAccueil(): Observable<Utilisateur> {
    return this.http.get<Utilisateur>(`${this.url}/refreshaccueil`);
  }
}
