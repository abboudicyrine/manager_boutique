import { Injectable, inject } from '@angular/core';
import { ConfigService } from './config.service';
import { first } from 'rxjs';

@Injectable({
    providedIn: 'root'
})
export class RedirectService {
    private configService = inject(ConfigService);

    /**
     * Redirects to the ONAS Portal based on the requested type (login or register).
     * @param type The redirection target.
     */
    redirectToPortal(type: 'login' | 'register') {
        this.configService
            .getConfig()
            .pipe(first())
            .subscribe((config) => {
                const baseUrl = type === 'login' ? config.loginUrl : config.registerUrl;
                const path = type === 'login' ? '/auth/login' : '/auth/signup';
                window.location.href = `${baseUrl}${path}`;
            });
    }

    /**
     * Redirects to a raw URL.
     * @param url The target URL.
     */
    redirectToUrl(url: string) {
        window.location.href = url;
    }
}
