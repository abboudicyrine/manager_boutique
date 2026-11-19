import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Encaissement } from '../models/encaissement.model';

@Injectable({
  providedIn: 'root',
})
export class PaiementService {
  private http = inject(HttpClient);
  private smtUrl = `${environment.endPoint}/newpaiement`;
  private pttUrl = `${environment.endPoint}/pttpaiement`;

  proceedPaySMT(encaissement: Encaissement): Observable<any> {
    const payload = { ...encaissement, usr: undefined };
    return this.http.post(`${this.smtUrl}/proceedpay`, payload);
  }

  proceedPayPTT(encaissement: Encaissement): Observable<any> {
    const payload = { ...encaissement, usr: undefined };
    return this.http.post(`${this.pttUrl}/proceedpay`, payload);
  }

  verifEncaissementPTT(idref: string): Observable<any> {
    return this.http.get(`${this.pttUrl}/verifEncaissement/${idref}`);
  }
}
