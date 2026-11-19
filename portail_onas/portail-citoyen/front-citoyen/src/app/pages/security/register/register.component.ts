import { Component, OnInit } from '@angular/core'
import { Router } from '@angular/router'
import { TranslateService } from '@ngx-translate/core'
import { NgxSpinnerService } from 'ngx-spinner'
import { ToastrService } from 'ngx-toastr'
import { Utilisateur } from 'src/app/model/utilisateur'
import { UtilisateurService } from 'src/app/services/utilisateur.service'

@Component({
  selector: 'app-register',
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.scss'],
})
export class RegisterComponent implements OnInit {
  utilisateur: Utilisateur = new Utilisateur()
  mdp2: string
  showPage: number = 1
  validMdp: boolean
  fieldType: boolean
  currentLang = ''
  selectedTypePiece: any = null
  listTypePiece: any[] = [
    {
      id: 'CIN',
      libelle: "Carte d'identité nationale",
      libelle_ar: 'بطاقة التعريف الوطنية',
    },
    {
      id: 'MATFISC',
      libelle: 'Matricule fiscal',
      libelle_ar: 'الرقم الضريبي',
    },
    {
      id: 'ONAS',
      libelle: 'Référence ONAS',
      libelle_ar: 'المرجع',
    }
  ]

  constructor(
    private utilisateurService: UtilisateurService,
    private router: Router,
    private spinner: NgxSpinnerService,
    private toastr: ToastrService,
    private translate: TranslateService,
  ) { }

  ngOnInit() {
    this.currentLang = this.translate.currentLang;
    this.translate.onLangChange.subscribe(event => {
      console.log(event)
      this.currentLang = event.lang;
    });
  }

  register() {
    this.spinner.show()
    this.utilisateur.typePieceIdentite = this.selectedTypePiece.id
    this.utilisateurService.Create(this.utilisateur).subscribe(
      (data) => {
        this.spinner.hide()
        if (data != null) {
          if (data.exist) {
            this.translate
              .get('error.msg-cmpt-exist')
              .subscribe((msg: string) => {
                this.toastr.warning('', msg, {
                  timeOut: 5000,
                  closeButton: true,
                  progressBar: true,
                })
              })
          } else if (data.existCodeOnas) {
            this.translate
              .get('error.msg-codeonas-exist')
              .subscribe((msg: string) => {
                this.toastr.warning('', msg, {
                  timeOut: 5000,
                  closeButton: true,
                  progressBar: true,
                })
              })
          } else if (data.codeOnasInvalid) {
            this.translate
              .get('error.msg-codeonas-invalid')
              .subscribe((msg: string) => {
                this.toastr.error('', msg, {
                  timeOut: 5000,
                  closeButton: true,
                  progressBar: true,
                })
              })
          } else {
            this.router.navigate(['security/login'])
            this.translate
              .get('succes.msg-compte-cree')
              .subscribe((msg: string) => {
                this.toastr.success('', msg, {
                  timeOut: 10000,
                  closeButton: true,
                  progressBar: true,
                })
              })
          }
        }
      },
      (error) => {
        this.spinner.hide()
        this.translate
          .get('error.msg-err-creation-cmpt')
          .subscribe((msg: string) => {
            this.toastr.error('', msg, {
              timeOut: 5000,
              closeButton: true,
              progressBar: true,
            })
          })
      },
    )
  }

  validConfirmPassword(event) {
    if (this.utilisateur.mdp == event) {
      this.validMdp = true
    } else {
      this.validMdp = false
    }
  }

  toggleFieldTextType() {
    this.fieldType = !this.fieldType
  }

  backToLogin() {
    this.router.navigate(['/security/login'])
  }
}
