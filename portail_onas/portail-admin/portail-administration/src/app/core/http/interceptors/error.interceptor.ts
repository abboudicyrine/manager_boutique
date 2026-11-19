import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { TranslateService } from '@ngx-translate/core';

import { AuthStore } from '../../auth/auth.store';
import { ToastService } from '../../ui/toast.service';
import { NO_REDIRECT, NO_TOAST } from '../context-tokens';

/**
 * Anti-spam state for toasts to prevent duplicate messages
 */
const lastErrorTime = new Map<string, number>();
const DEFAULT_COOLDOWN = 3000; // 3 seconds
const OFFLINE_COOLDOWN = 10000; // 10 seconds for backend offline

function shouldShowError(message: string, cooldown: number = DEFAULT_COOLDOWN): boolean {
  const now = Date.now();
  const lastTime = lastErrorTime.get(message) || 0;
  if (now - lastTime > cooldown) {
    lastErrorTime.set(message, now);
    return true;
  }
  return false;
}

export const errorInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthStore);
  const toast = inject(ToastService);
  const router = inject(Router);
  const translate = inject(TranslateService);

  return next(req).pipe(
    catchError((err: unknown) => {
      const noToast = req.context.get(NO_TOAST);
      const noRedirect = req.context.get(NO_REDIRECT);

      if (err instanceof HttpErrorResponse) {
        let userMessage = 'Une erreur inattendue est survenue.';
        let toastTitle: string | null = null;
        let currentCooldown = DEFAULT_COOLDOWN;
        let severity: 'error' | 'warn' | 'info' = 'error';

        // 1. Determine user-friendly message and severity based on status
        switch (err.status) {
          case 0:
            // Status 0: Serveur ONAS indisponible (10s lock)
            userMessage = 'Serveur ONAS indisponible';
            currentCooldown = OFFLINE_COOLDOWN;
            severity = 'error';
            break;
          case 400:
            userMessage = 'Requête invalide. Veuillez vérifier les informations saisies.';
            severity = 'error';
            break;
          case 401:
            // Status 401: Clear session, show warning, optional redirect
            if (req.url.includes('Authentification')) {
              userMessage = 'Identifiant ou mot de passe incorrect.';
              severity = 'error';
            } else {
              userMessage = 'Votre session a expiré. Veuillez vous reconnecter.';
              severity = 'warn';
              auth.clearSession();
              if (!noRedirect && !router.url.includes('/auth/login')) {
                router.navigateByUrl('/auth/login');
              }
            }
            break;
          case 403:
            // Status 403: Warning toast, no redirect
            if (req.url.includes('Authentification') && err.error && err.error.code === 'ACCOUNT_BLOCKED') {
              userMessage = translate.instant('auth.login.accountBlockedMessage');
              toastTitle = translate.instant('auth.login.accountBlockedTitle');
              severity = 'error';
            } else {
              userMessage = "Accès refusé. Vous n'avez pas les droits nécessaires.";
              severity = 'warn';
            }
            break;
          case 404:
            // Status 404: Info toast
            userMessage = 'Ressource introuvable.';
            severity = 'info';
            break;
          case 500:
            userMessage = 'Erreur serveur. Veuillez réessayer plus tard.';
            severity = 'error';
            break;
          default:
            userMessage = 'Une erreur inattendue est survenue.';
            severity = 'error';
            break;
        }

        const businessCode = err.error?.code;
        const handledBusinessErrors = [
          'SIC_PRESTATION_MISMATCH',
          'SIC_SERVICE_UNAVAILABLE',
          'SIC_SERVICE_TIMEOUT',
          'INVALID_SIC_PRESTATION',
          'INVALID_WORKFLOW_TRANSITION'
        ];
        const isHandledBusinessError = businessCode && handledBusinessErrors.includes(businessCode);

        // 2. Display Toast with Anti-Spam
        if (!noToast && !isHandledBusinessError && shouldShowError(userMessage, currentCooldown)) {
          const summary = toastTitle || (severity === 'error' ? 'Erreur API' : severity === 'warn' ? 'Attention' : 'Information');
          
          if (severity === 'error') toast.error(summary, userMessage);
          else if (severity === 'warn') toast.warn(summary, userMessage);
          else toast.info(summary, userMessage);
        }

        // 3. Log for developers (raw technical info + correlation id)
        const correlationId = err.headers.get('X-Correlation-Id');
        console.error(`[HTTP ${err.status}] ${req.method} ${req.url}`, {
          error: err,
          correlationId: correlationId || 'N/A'
        });
      }

      return throwError(() => err);
    })
  );
};
