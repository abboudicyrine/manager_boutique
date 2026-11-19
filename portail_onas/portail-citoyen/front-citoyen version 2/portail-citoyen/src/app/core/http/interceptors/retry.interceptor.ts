import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { timer, throwError } from 'rxjs';
import { catchError, mergeMap, retry } from 'rxjs/operators';
import { SKIP_RETRY } from '../context-tokens';

// (retry only 503, 2 retries, backoff)
export const retry503Interceptor: HttpInterceptorFn = (req, next) => {
  if (req.context.get(SKIP_RETRY)) return next(req);

  return next(req).pipe(
    retry({
      count: 2, // total retries
      delay: (error, retryCount) => {
        if (error instanceof HttpErrorResponse && error.status === 503) {
          // backoff: 300ms, 600ms
          return timer(300 * retryCount);
        }
        return throwError(() => error);
      }
    }),
    catchError((e) => throwError(() => e))
  );
};
