import { HttpClient, HttpParams } from '@angular/common/http';
import { inject } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse, PaginatedResponse } from '../models/api-infra.model';

export abstract class BaseApiService {
    protected http = inject(HttpClient);
    protected readonly baseUrl = environment.endPoint;

    protected get<T>(path: string, params?: any): Observable<T> {
        return this.http.get<T>(`${this.baseUrl}${path}`, { params: this.createParams(params) });
    }

    protected post<T>(path: string, body: any): Observable<T> {
        return this.http.post<T>(`${this.baseUrl}${path}`, body);
    }

    protected put<T>(path: string, body: any): Observable<T> {
        return this.http.put<T>(`${this.baseUrl}${path}`, body);
    }

    protected delete<T>(path: string): Observable<T> {
        return this.http.delete<T>(`${this.baseUrl}${path}`);
    }

    private createParams(params?: any): HttpParams {
        let httpParams = new HttpParams();
        if (params) {
            Object.keys(params).forEach((key) => {
                if (params[key] !== undefined && params[key] !== null) {
                    httpParams = httpParams.append(key, params[key]);
                }
            });
        }
        return httpParams;
    }
}
