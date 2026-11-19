import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { finalize } from 'rxjs/operators';
import { LoaderStore } from '../../ui/loader.store';
import { SKIP_LOADER } from '../context-tokens';

export const loaderInterceptor: HttpInterceptorFn = (req, next) => {
    // Skip loading for specific requests if context token is present
    if (req.context.get(SKIP_LOADER)) return next(req);
    
    // Also check for legacy 'skip-loader' header
    if (req.headers.get('skip-loader')) return next(req);

    // Skip loader for translation files
    if (req.url.includes('/i18n/')) return next(req);

    const loader = inject(LoaderStore);
    loader.start(200);

    return next(req).pipe(
        finalize(() => {
            loader.stop();
        })
    );
};
