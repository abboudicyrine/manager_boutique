import { HttpInterceptorFn } from '@angular/common/http';
import { CORRELATION_ID } from '../context-tokens';

function createId(): string {
  // lightweight correlation id (good enough for client-side tracing)
  return `${Date.now()}-${Math.random().toString(16).slice(2)}`;
}

export const correlationInterceptor: HttpInterceptorFn = (req, next) => {
  const provided = req.context.get(CORRELATION_ID);
  const correlationId = provided ?? createId();

  const cloned = req.clone({
    setHeaders: { 'X-Correlation-Id': correlationId },
  });

  return next(cloned);
};
