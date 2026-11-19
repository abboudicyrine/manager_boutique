import { Component, OnInit } from '@angular/core'
import { ActivatedRoute, Router } from '@angular/router'
import { TranslateService } from '@ngx-translate/core'
import { NgxSpinnerService } from 'ngx-spinner'
import { ToastrService } from 'ngx-toastr'
import { SessionStorageService } from 'ngx-webstorage'
import { Utilisateur } from 'src/app/model/utilisateur'
import { UtilisateurService } from 'src/app/services/utilisateur.service'
import { Location } from '@angular/common'
import {
  loadLogged,
} from 'src/app/store/actions'
import { Store } from '@ngrx/store'
import { InformationUtilisateurState } from 'src/app/store/informationUtilisateurState'

@Component({
  selector: 'app-login',
  templateUrl: './login.component.html',
  styleUrls: ['./login.component.scss'],
})

export class LoginComponent implements OnInit {
  utilisateur: Utilisateur = {}
  submitted = false
  showPage: number = 1
  fieldType: boolean

  constructor(
    private utilisateurService: UtilisateurService,
    private sessionStorageService: SessionStorageService,
    private router: Router,
    private toastr: ToastrService,
    private spinner: NgxSpinnerService,
    private translate: TranslateService,
    private _activateRoute: ActivatedRoute,
    private location: Location,
    private store: Store<InformationUtilisateurState>,
  ) {
    this._activateRoute.queryParams.subscribe((params) => {
      const id = params['id']
      if (id && id !== '') {
        this.utilisateurService.Validation(id).subscribe(
          (data) => {
            this.toastr.success(
              'Votre compte est activé avec succès. Vous pouvez désormais accéder à votre espace',
              '',
            )
            this.location.replaceState(this.location.path().split('?')[0], '')
          },
          (error) => {
            this.toastr.error("Problème lors de l'activation du compte", '')
            this.location.replaceState(this.location.path().split('?')[0], '')
          },
        )
      }
    })
  }

  ngOnInit() { }

  login() {
    this.submitted = true
    if (!this.utilisateur.login || !this.utilisateur.mdp) {
      this.translate.get('error.msg-err-log-obl').subscribe((msg: string) => {
        this.toastr.error('', msg, {
          timeOut: 5000,
          closeButton: true,
          progressBar: true,
        })
      })
    } else {
      this.spinner.show()
      this.utilisateurService.Authentification(this.utilisateur).subscribe(
        (data: any) => {
          this.spinner.hide()
          if (!data.bloquer && !data.unauthorized) {
            this.sessionStorageService.store('token', data.token)
            this.sessionStorageService.store('loginHeader', data.user.login)
            this.sessionStorageService.store('utilisateur', data.user)
            this.store.dispatch(loadLogged({ logged: true }))
            this.router.navigate(['accueil/dashboard'])
          } else if (data.bloquer === '1') {
            this.translate
              .get('error.msg-err-compte-bloque')
              .subscribe((msg: string) => {
                this.toastr.error('', msg, {
                  timeOut: 8000,
                  closeButton: true,
                  progressBar: true,
                })
              })
          } else if (data.unauthorized === '1') {
            this.translate
              .get('error.msg-err-log-inc')
              .subscribe((msg: string) => {
                this.toastr.error('', msg, {
                  timeOut: 8000,
                  closeButton: true,
                  progressBar: true,
                })
              })
          }
        },
        (error) => {
          this.spinner.hide()
        },
      )
    }
  }

  changePage(num) {
    this.showPage = num
  }

  toggleFieldTextType() {
    this.fieldType = !this.fieldType
  }
}
