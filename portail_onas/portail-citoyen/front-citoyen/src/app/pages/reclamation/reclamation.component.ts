

import { Component, OnInit } from '@angular/core'
import { TranslateService } from '@ngx-translate/core'
import { NgxSpinnerService } from 'ngx-spinner'
import { ToastrService } from 'ngx-toastr'
import { SessionStorageService } from 'ngx-webstorage'
import { listArrondissement } from 'src/app/Utils/listArrondissement'

import { Reclamation } from 'src/app/model/reclamation'
import { TypePrestation } from 'src/app/model/typeprestation'
import { Utilisateur } from 'src/app/model/utilisateur'
import { ReclamationService } from 'src/app/services/reclamation.service'
import { TypeprestationService } from 'src/app/services/typeprestation.service'


@Component({
  selector: 'app-reclamation',
  templateUrl: './reclamation.component.html',
  styleUrls: ['./reclamation.component.scss'],
})
export class ReclamationComponent implements OnInit {
  cities = listArrondissement;
  utilisateur: Utilisateur = {}
  listTypePrestation: TypePrestation[] = []
  selectedTypePrs: TypePrestation
  reclamation: Reclamation = {}
  currentLanguage: string
  constructor(
    private sessionStorageService: SessionStorageService,
    private typeprestationService: TypeprestationService,
    private reclamationService: ReclamationService,
    private spinner: NgxSpinnerService,
    private toastr: ToastrService,
    private translate: TranslateService,
  ) { }

  ngOnInit(): void {
    this.currentLanguage = this.translate.currentLang
    this.utilisateur = this.sessionStorageService.retrieve('utilisateur')
    this.reclamation.nomPrenom = this.utilisateur.name
    this.reclamation.usr = this.utilisateur.login
    this.listTypeReclamation()
  }

  listTypeReclamation() {
    this.typeprestationService.ListAll().subscribe((data: TypePrestation[]) => {
      this.listTypePrestation = data
    })
  }

  addreclamation() {
    if (
      !this.selectedTypePrs ||
      !this.reclamation.nomPrenom ||
      !this.reclamation.ville ||
      !this.reclamation.rueCodePostal ||
      !this.reclamation.lieuReclamation ||
      !this.reclamation.telMobile
    ) {
      this.spinner.hide()
      this.translate
        .get('error.msg-err-champs-obl')
        .subscribe((msg: string) => {
          this.toastr.error('', msg, {
            timeOut: 5000,
            closeButton: true,
            progressBar: true,
          })
        })
      return
    }
    this.reclamation.idTypPrt = this.selectedTypePrs.idBase
    this.reclamation.type = this.selectedTypePrs.libTypPrt

    console.log(this.reclamation)

    this.spinner.show()
    this.reclamationService.Create(this.reclamation).subscribe(
      (data) => {
        this.reclamation = {}
        this.selectedTypePrs = {}
        console.log(data)
        this.spinner.hide()
        this.translate
          .get('succes.msg-suc-envoi-rec')
          .subscribe((msg: string) => {
            this.toastr.success('', msg, {
              timeOut: 5000,
              closeButton: true,
              progressBar: true,
            })
            setTimeout(() => {
              window.location.reload();
            }, 5000);
          })
      },
      (error) => {
        this.reclamation = {}
        this.selectedTypePrs = {}
        this.spinner.hide()
        this.translate
          .get('error.msg-err-creation-rec')
          .subscribe((msg: string) => {
            this.toastr.error('', msg, {
              timeOut: 8000,
              closeButton: true,
              progressBar: true,
            })
            /*         setTimeout(() => {
                      window.location.reload();
                    }, 8000); */
          })
      },

    )
  }

  clearReclamation() {
    this.reclamation = {}
    this.selectedTypePrs = {}
  }
}
