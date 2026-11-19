import { HTTP_INTERCEPTORS } from '@angular/common/http';
import { ApplicationConfig, provideZonelessChangeDetection } from '@angular/core';
import {
  provideRouter,
  withEnabledBlockingInitialNavigation,
  withInMemoryScrolling,
} from '@angular/router';

import Aura from '@primeuix/themes/aura';
import { providePrimeNG } from 'primeng/config';

import { appRoutes } from './app.routes';
import { provideTranslateLoader, provideTranslateService } from '@ngx-translate/core';
import { TranslateHttpLoader, provideTranslateHttpLoader } from '@ngx-translate/http-loader';

import { ConfirmationService } from 'primeng/api';
import { provideCoreHttp } from './core/http/http.providers';

export const appConfig: ApplicationConfig = {
  providers: [
    provideRouter(
      appRoutes,
      withInMemoryScrolling({
        anchorScrolling: 'enabled',
        scrollPositionRestoration: 'enabled',
      }),
      withEnabledBlockingInitialNavigation(),
    ),

    provideCoreHttp(),

    provideTranslateService({
      defaultLanguage: 'fr',
      loader: provideTranslateLoader(TranslateHttpLoader)
    }),

    provideTranslateHttpLoader({
      prefix: '/i18n/',
      suffix: '.json'
    }),

    provideZonelessChangeDetection(),

    providePrimeNG({
      theme: { preset: Aura, options: { darkModeSelector: '.app-dark' } },
    }),
    ConfirmationService,
  ],
};
