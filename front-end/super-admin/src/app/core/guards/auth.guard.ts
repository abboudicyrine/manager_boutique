import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from '../services/auth.service';

/**
 * Functional route guard ensuring user is authenticated as SUPER_ADMIN.
 * Redirects unauthenticated requests to /auth/login.
 * Rejects accounts with other roles (e.g. ADMIN_BOUTIQUE) to /auth/access-denied.
 */
export const authGuard: CanActivateFn = () => {
  const authService = inject(AuthService);
  const router = inject(Router);

  if (!authService.isAuthenticated()) {
    return router.createUrlTree(['/auth/login']);
  }

  const user = authService.currentUser();
  if (user && user.role !== 'SUPER_ADMIN') {
    return router.createUrlTree(['/auth/access-denied']);
  }

  return true;
};
