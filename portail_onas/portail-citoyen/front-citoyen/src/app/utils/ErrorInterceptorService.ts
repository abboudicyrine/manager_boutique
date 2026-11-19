import {
  HttpInterceptor,
  HttpRequest,
  HttpHandler,
  HttpEvent,
  HttpResponse,
  HttpErrorResponse,
} from '@angular/common/http'
import { tap, filter, catchError } from 'rxjs/operators'
import { Router } from '@angular/router'
import { Observable, throwError } from 'rxjs'
import { Injectable } from '@angular/core'
import { ToastrService } from 'ngx-toastr'
import { NgxSpinnerService } from 'ngx-spinner'
import { Store } from '@ngrx/store'
import { InformationUtilisateurState } from '../store/informationUtilisateurState'
import {
  loadListRole,
  loadLogged,
  loadNbreImpayees,
  loadNbreNotification,
  loadNbreReclamEnAnnul,
  loadNbreReclamEnCours,
} from '../store/actions'
import { SessionStorageService } from 'ngx-webstorage'
@Injectable()
export class ErrorInterceptorService implements HttpInterceptor {
  constructor(
    private router: Router,
    private toastrService: ToastrService,
    private spinner: NgxSpinnerService,
    private store: Store<InformationUtilisateurState>,
    private sessionStorageService: SessionStorageService,
  ) {}

  intercept(
    req: HttpRequest<any>,
    next: HttpHandler,
  ): Observable<HttpEvent<any>> {
    return next.handle(req).pipe(
      filter((event) => event instanceof HttpResponse),
      tap((event: HttpResponse<any>) => {
        this.spinner.hide()
        if (event.url.includes('/api')) {
          this.spinner.hide()
        }
      }),
      catchError((error: HttpErrorResponse) => {
        if (error.url.includes('/api')) {
          if (error.status === 401 || error.status === 403) {
            this.spinner.hide()
            this.router.navigate(['/security/login'])
            this.resetState()
            this.sessionStorageService.clear()
            this.toastrService.error('Veuillez vous reconnecter')
            return throwError('Veuillez vous reconnecter')
          } else {
            this.spinner.hide()
            console.log('interceptor :', error)
            this.toastrService.error('Problème serveur', 'Erreur', {
              timeOut: 2000,
              closeButton: true,
              progressBar: true,
            })
            return throwError(error.error)
          }
        }
      }),
    )
  }

  private resetState() {
    this.store.dispatch(loadListRole({ listRole: [] }))
    this.store.dispatch(loadNbreImpayees({ nbreImpayees: 0 }))
    this.store.dispatch(
      loadNbreReclamEnCours({
        nbreReclamEnCours: 0,
      }),
    )
    this.store.dispatch(
      loadNbreReclamEnAnnul({
        nbreReclamEnAnnul: 0,
      }),
    )
    this.store.dispatch(
      loadNbreNotification({
        nbreNotification: 0,
      }),
    )
    this.store.dispatch(
      loadLogged({
        logged: false,
      }),
    )
  }
}
