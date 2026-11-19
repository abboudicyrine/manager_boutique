import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { AuthStore } from '../../auth/auth.store';
import { SKIP_AUTH } from '../context-tokens';
import { TranslateService } from '@ngx-translate/core';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  if (req.context.get(SKIP_AUTH)) return next(req);

  const auth = inject(AuthStore);
  const translate = inject(TranslateService);
  const token = auth.token();
  const lang = translate.currentLang || translate.defaultLang || 'fr';

  let headers: { [name: string]: string } = {
    'Accept-Language': lang
  };

  if (token) {
    headers['Authorization'] = `Bearer ${token}`;
    const login = auth.user()?.login || localStorage.getItem('onas.login_header') || sessionStorage.getItem('onas.login_header');
    if (login) {
      headers['LoginHeader'] = login;
    }
  }

  return next(
    req.clone({
      setHeaders: headers,
    })
  );
};
