import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { HistoRoleClient } from '../../../core/models/histo-role-client.model';
import { Utilisateur } from '../../../core/models/utilisateur.model';

@Injectable({
  providedIn: 'root',
})
export class PoliceService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/utilisateur`;

  refreshAccueil(): Observable<Utilisateur> {
    return this.http.get<Utilisateur>(`${this.url}/refreshaccueil`);
  }

  addContrat(histRoleClient: HistoRoleClient): Observable<any> {
    return this.http.post(`${this.url}/addbranchement`, histRoleClient);
  }

  enleverContrat(histoRoleClient: HistoRoleClient): Observable<any> {
    return this.http.post(`${this.url}/enleverbranchement`, histoRoleClient);
  }
}
