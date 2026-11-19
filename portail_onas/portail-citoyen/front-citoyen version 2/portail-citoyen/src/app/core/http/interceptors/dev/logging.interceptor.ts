import { HttpInterceptorFn } from '@angular/common/http';
import { isDevMode } from '@angular/core';
import { finalize } from 'rxjs/operators';

export const loggingInterceptor: HttpInterceptorFn = (req, next) => {
  if (!isDevMode()) return next(req);

  const started = performance.now();
  console.log('[HTTP]', req.method, req.urlWithParams);

  return next(req).pipe(
    finalize(() => {
      const ms = Math.round(performance.now() - started);
      console.log('[HTTP]', req.method, req.urlWithParams, `${ms}ms`);
    })
  );
};