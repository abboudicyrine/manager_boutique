import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from '../services/auth.service';
import { LanguageService } from '../services/language.service';
import { environment } from '../../../environments/environment';

/**
 * Functional HTTP authentication interceptor for Boutique Admin.
 * - Appends in-memory Bearer token to outgoing API requests (never to third-party URLs).
 * - Propagates Accept-Language header based on current user language (fr / ar).
 * - Handles 401 Unauthorized by logging out.
 * - Handles 403 Forbidden by redirecting to /auth/access-denied.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const authService = inject(AuthService);
  const router = inject(Router);
  const languageService = inject(LanguageService);

  const token = authService.accessToken();
  const isApiUrl = req.url.startsWith('/') || req.url.startsWith(environment.apiUrl);
  const isLoginUrl = req.url.includes('/api/auth/login');

  const headersConfig: Record<string, string> = {};

  if (token && isApiUrl && !isLoginUrl) {
    headersConfig['Authorization'] = `Bearer ${token}`;
  }

  // Propagate Accept-Language header
  const currentLang = languageService.currentLang();
  if (currentLang && isApiUrl) {
    headersConfig['Accept-Language'] = currentLang;
  }

  const authReq = Object.keys(headersConfig).length > 0
    ? req.clone({ setHeaders: headersConfig })
    : req;

  return next(authReq).pipe(
    catchError((error: HttpErrorResponse) => {
      if (error.status === 401 && !isLoginUrl) {
        authService.logout();
      } else if (error.status === 403) {
        router.navigate(['/auth/access-denied']);
      }
      return throwError(() => error);
    })
  );
};
