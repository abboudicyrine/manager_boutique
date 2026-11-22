import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

/**
 * Functional route guard ensuring user is authenticated as ADMIN_BOUTIQUE.
 * Redirects unauthenticated requests to /auth/login.
 * Rejects accounts with other roles (e.g. SUPER_ADMIN) to /auth/access-denied.
 */
export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/auth/login']);
  }

  const user = authService.currentUser();
  if (user && user.role !== 'ADMIN_BOUTIQUE') {
    return router.createUrlTree(['/auth/access-denied']);
  }

  return true;
};
