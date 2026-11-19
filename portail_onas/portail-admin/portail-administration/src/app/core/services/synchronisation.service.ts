import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class SynchronisationService {
  private readonly http = inject(HttpClient);
  private readonly apiUrl = `${environment.endPoint}/synchronisation`;

  getTypes(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/types`);
  }

  getStatus(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/status`);
  }

  getHistory(page: number, pageSize: number, nomObjet?: string): Observable<any> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());
    
    if (nomObjet) {
      params = params.set('nomObjet', nomObjet);
    }

    return this.http.get<any>(`${this.apiUrl}/history`, { params });
  }

  runModule(nomObjet: string, userLogin?: string): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/run/${nomObjet}`, { userLogin });
  }

  runModules(modules: string[], userLogin?: string): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/run`, { modules, userLogin });
  }

  runAll(): Observable<any> {
    return this.http.post<any>(`${this.apiUrl}/run-all`, {});
  }

  getConfigurations(): Observable<any[]> {
    return this.http.get<any[]>(`${this.apiUrl}/config`);
  }

  updateConfigurations(configurations: any[]): Observable<any> {
    return this.http.put<any>(`${this.apiUrl}/config`, { configurations });
  }
}
