import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { TimeoutError, throwError } from 'rxjs';
import { catchError, timeout } from 'rxjs/operators';
import { TIMEOUT_MS } from '../context-tokens';

export const timeoutInterceptor: HttpInterceptorFn = (req, next) => {
  const ms = req.context.get(TIMEOUT_MS);

  return next(req).pipe(
    timeout(ms),
    catchError((err) => {
      if (err instanceof TimeoutError) {
        return throwError(() =>
          new HttpErrorResponse({
            status: 408, // HTTP 408 = Request Timeout
            statusText: 'Request Timeout',
            url: req.url,
          })
        );
      }
      return throwError(() => err);
    })
  );
};
