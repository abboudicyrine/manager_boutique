import { Component, OnInit } from '@angular/core'
import { NgbModal, ModalDismissReasons } from '@ng-bootstrap/ng-bootstrap'
import { Store, select } from '@ngrx/store'
import { SessionStorageService } from 'ngx-webstorage'
import { Observable } from 'rxjs'
import { Utilisateur } from 'src/app/model/utilisateur'
import { InformationUtilisateurState } from 'src/app/store/informationUtilisateurState'
import {
  getNbreImpayees,
  getNbreNotification,
  getNbreReclamEnAnnul,
  getNbreReclamEnCours,
} from 'src/app/store/selectors'

@Component({
  selector: 'app-stats',
  templateUrl: './stats.component.html',
  styleUrls: ['./stats.component.scss'],
})
export class StatsComponent implements OnInit {
  closeResult: string
  utilisateur: Utilisateur = {}
  nbreImpayees$: Observable<number> = this.store.pipe(select(getNbreImpayees))
  nbreReclamEnCours$: Observable<number> = this.store.pipe(
    select(getNbreReclamEnCours),
  )
  nbreReclamEnAnnul$: Observable<number> = this.store.pipe(
    select(getNbreReclamEnAnnul),
  )
  nbreNotification$: Observable<number> = this.store.pipe(
    select(getNbreNotification),
  )
  constructor(
    private modalService: NgbModal,
    private store: Store<InformationUtilisateurState>,
  ) {}

  ngOnInit(): void {
  }

    /*modal action*/
    open(content, type, modalDimension, police) {
      if (modalDimension === 'sm' && type === 'modal_mini') {
        this.modalService
          .open(content, {
            windowClass: 'modal-mini',
            size: 'sm',
            centered: true,
          })
          .result.then(
            (result) => {
              this.closeResult = 'Closed with: $result'
            },
            (reason) => {
              this.closeResult = 'Dismissed $this.getDismissReason(reason)'
            },
          )
      } else if (modalDimension === '' && type === 'Notification') {
        this.modalService
          .open(content, { windowClass: 'modal-danger', centered: true })
          .result.then(
            (result) => {
              this.closeResult = 'Closed with: $result'
            },
            (reason) => {
              this.closeResult = 'Dismissed $this.getDismissReason(reason)'
            },
          )
      } else {
        this.modalService.open(content, { centered: true }).result.then(
          (result) => {
            this.closeResult = 'Closed with: $result'
          },
          (reason) => {
            this.closeResult = 'Dismissed $this.getDismissReason(reason)'
          },
        )
      }
    }
}
