import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { HistoReclamation } from '../../../core/models/histo-reclamation.model';

@Injectable({
  providedIn: 'root',
})
export class HistoReclamationService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/historeclamation`;

  listEnCoursByUser(): Observable<HistoReclamation[]> {
    return this.http.get<HistoReclamation[]>(`${this.url}/listencoursbyuser`);
  }

  listAnnuleesByUser(): Observable<HistoReclamation[]> {
    return this.http.get<HistoReclamation[]>(`${this.url}/listannulbyuser`);
  }
}
