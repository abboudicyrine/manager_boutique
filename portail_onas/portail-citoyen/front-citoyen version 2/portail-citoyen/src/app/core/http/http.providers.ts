import { EnvironmentProviders, makeEnvironmentProviders } from '@angular/core';
import {
  provideHttpClient,
  withInterceptors,
  withInterceptorsFromDi,
} from '@angular/common/http';
import { MessageService } from 'primeng/api';

import { correlationInterceptor } from './interceptors/correlation.interceptor';
import { authInterceptor } from './interceptors/auth.interceptor';
import { loaderInterceptor } from './interceptors/loader.interceptor';
import { errorInterceptor } from './interceptors/error.interceptor';

export function provideCoreHttp(): EnvironmentProviders {
  return makeEnvironmentProviders([
    provideHttpClient(
      // ✅ functional interceptors wrap everything
      withInterceptors([
        correlationInterceptor,
        authInterceptor,
        loaderInterceptor,
        errorInterceptor,
      ]),
      // ✅ then include DI interceptors (FakeBackendInterceptor)
      withInterceptorsFromDi()
    ),
    MessageService,
  ]);
}
