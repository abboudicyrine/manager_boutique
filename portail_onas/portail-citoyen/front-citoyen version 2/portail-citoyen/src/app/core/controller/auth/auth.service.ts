import { HttpClient, HttpContext } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { LoginRequest, LoginResponse } from '../../auth/auth.models';
import { NO_TOAST, SKIP_AUTH, SKIP_LOADER } from '../../http/context-tokens';

@Injectable({ providedIn: 'root' })
export class AuthService {
  constructor(private readonly http: HttpClient) {}

  login(payload: LoginRequest): Observable<LoginResponse> {
    return this.http.post<LoginResponse>('/api/auth/login', payload, {
      context: new HttpContext()
        .set(SKIP_AUTH, true)
        .set(NO_TOAST, true), // optional: let page show its own errors
    });
  }

  healthCheck(): Observable<void> {
    return this.http.get<void>('/api/health', {
      context: new HttpContext().set(SKIP_LOADER, true),
    });
  }
}
