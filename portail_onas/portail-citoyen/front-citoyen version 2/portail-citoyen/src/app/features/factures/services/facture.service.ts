import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Facture } from '../../../core/models/facture.model';

@Injectable({
  providedIn: 'root',
})
export class FactureService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/facture`;

  listImpayeesByUser(): Observable<Facture[]> {
    return this.http.get<Facture[]>(`${this.url}/listimpbyiduser`);
  }

  nbreImpayeesByUser(): Observable<number> {
    return this.http.get<number>(`${this.url}/nbreimpbyiduser`);
  }

  getByIdBase(idBase: string): Observable<Facture> {
    return this.http.get<Facture>(`${this.url}/getbyidbase/${idBase}`);
  }
}
