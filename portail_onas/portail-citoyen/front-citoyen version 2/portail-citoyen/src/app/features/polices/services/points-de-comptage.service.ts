import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { PointsDeComptage } from '../models/points-de-comptage.model';

@Injectable({
  providedIn: 'root',
})
export class PointsDeComptageService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/pointsdecomptage`;

  getByIdBase(idBase: string): Observable<PointsDeComptage> {
    return this.http.get<PointsDeComptage>(`${this.url}/getbyidbase/${idBase}`);
  }

  getByIdWithAllDetails(idPdl: string, idClient: string): Observable<PointsDeComptage> {
    return this.http.get<PointsDeComptage>(`${this.url}/getbyidwithalldetails/${idPdl}/${idClient}`);
  }

  getByIdWithAllDetails2(idPdl: string): Observable<PointsDeComptage> {
    return this.http.get<PointsDeComptage>(`${this.url}/getbyidwithalldetails2/${idPdl}`);
  }
}
