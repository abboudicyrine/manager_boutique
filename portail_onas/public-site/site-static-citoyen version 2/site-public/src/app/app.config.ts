import { provideHttpClient } from '@angular/common/http';
import { ApplicationConfig, provideZonelessChangeDetection, provideAppInitializer, inject } from '@angular/core';
import { provideRouter, withEnabledBlockingInitialNavigation, withInMemoryScrolling } from '@angular/router';
import { provideAnimationsAsync } from '@angular/platform-browser/animations/async';

import Aura from '@primeuix/themes/aura';
import { providePrimeNG } from 'primeng/config';
import { provideTranslateLoader, provideTranslateService } from '@ngx-translate/core';
import { TranslateHttpLoader, provideTranslateHttpLoader } from '@ngx-translate/http-loader';

import { MessageService, ConfirmationService } from 'primeng/api';
import { appRoutes } from './app.routes';
import { LanguageService } from './core/services/language.service';

export const appConfig: ApplicationConfig = {
    providers: [
        provideRouter(
            appRoutes,
            withInMemoryScrolling({
                anchorScrolling: 'enabled',
                scrollPositionRestoration: 'enabled'
            }),
            withEnabledBlockingInitialNavigation()
        ),
        provideHttpClient(),
        provideAnimationsAsync(),
        provideZonelessChangeDetection(),
        provideTranslateService({
            defaultLanguage: 'fr',
            loader: provideTranslateLoader(TranslateHttpLoader)
        }),
        provideTranslateHttpLoader({
            prefix: './assets/i18n/',
            suffix: '.json'
        }),
        provideAppInitializer(() => {
            const languageService = inject(LanguageService);
            languageService.init();
            return Promise.resolve();
        }),
        providePrimeNG({
            theme: { preset: Aura, options: { darkModeSelector: '.app-dark' } }
        }),
        MessageService,
        ConfirmationService
    ]
};
