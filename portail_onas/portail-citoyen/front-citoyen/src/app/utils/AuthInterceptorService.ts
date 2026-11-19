import { Injectable } from '@angular/core';
import {HttpEvent, HttpInterceptor, HttpHandler, HttpRequest, HttpResponse} from '@angular/common/http';
import { Observable } from 'rxjs';

import { map, catchError } from 'rxjs/operators';
import { SessionStorageService } from 'ngx-webstorage';
import { NgxSpinnerService } from 'ngx-spinner';
const TOKEN_HEADER_KEY = 'Authorization';
const CONTENT_TYPE_KEY = 'Content-Type';
const ACCEPT_KEY = 'Accept';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {

  constructor( private _sessionStorageService: SessionStorageService, private spinner: NgxSpinnerService) { }

  intercept(req: HttpRequest<any>, next: HttpHandler): Observable<HttpEvent<any>> {
    const lang = localStorage.getItem('lang') || 'fr';
    const token = this._sessionStorageService.retrieve('token');
    const loginHeader = this._sessionStorageService.retrieve('loginHeader');
    if (token != null) {
     req = req.clone({
        setHeaders: {
          'Authorization': `Bearer ${token}`,
          'loginHeader':`${loginHeader}`,
          'Accept-Language': lang

        },
      });
    }
    this.spinner.show();
    return next.handle(req);
  }
}
