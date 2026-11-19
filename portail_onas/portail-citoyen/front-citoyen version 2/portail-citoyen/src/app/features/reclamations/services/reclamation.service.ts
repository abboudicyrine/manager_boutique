import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Reclamation } from '../../../core/models/reclamation.model';
import { TypePrestation } from '../../../core/models/type-prestation.model';

@Injectable({
  providedIn: 'root',
})
export class ReclamationService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/reclamation`;
  private typeUrl = `${environment.endPoint}/typeprestation`;

  create(reclamation: Reclamation): Observable<any> {
    const payload = { ...reclamation, usr: undefined };
    return this.http.post(`${this.url}/create`, payload);
  }

  listAllTypes(): Observable<TypePrestation[]> {
    return this.http.get<TypePrestation[]>(`${this.typeUrl}/listall`);
  }
}
