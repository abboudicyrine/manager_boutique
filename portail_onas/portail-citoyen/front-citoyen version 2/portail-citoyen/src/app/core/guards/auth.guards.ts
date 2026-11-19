import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthStore } from '../auth/auth.store';

export const authGuard: CanActivateFn = (route, state) => {
    const router = inject(Router);
    const authStore = inject(AuthStore);

    // Check for legacy reset password hash link in the browser URL
    const hash = window.location.hash;
    if (hash && (hash.includes('security/changepw') || hash.includes('changepw'))) {
        const queryParams: any = {};
        const hashParts = hash.split('?');
        if (hashParts.length > 1) {
            const searchParams = new URLSearchParams(hashParts[1]);
            searchParams.forEach((value, key) => {
                queryParams[key] = value;
            });
        }
        router.navigate(['/auth/reset-password'], { queryParams });
        return false;
    }

    if (authStore.isAuthenticated()) {
        return true;
    }

    router.navigate(['/auth/login'], { queryParams: { returnUrl: state.url } });
    return false;
};

export const guestGuard: CanActivateFn = (route, state) => {
    const router = inject(Router);
    const authStore = inject(AuthStore);

    if (!authStore.isAuthenticated()) {
        return true;
    }

    router.navigate(['/dashboard']);
    return false;
};
