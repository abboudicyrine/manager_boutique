import { Component, OnInit } from '@angular/core'
import { Store, select } from '@ngrx/store'
import { SessionStorageService } from 'ngx-webstorage'
import { Observable } from 'rxjs'
import { Utilisateur } from 'src/app/model/utilisateur'
import { UtilisateurService } from 'src/app/services/utilisateur.service'
import {
  loadListRole,
  loadLogged,
  loadNbreImpayees,
  loadNbreNotification,
  loadNbreReclamEnAnnul,
  loadNbreReclamEnCours,
} from 'src/app/store/actions'
import { InformationUtilisateurState } from 'src/app/store/informationUtilisateurState'
import { getLogged } from 'src/app/store/selectors'

@Component({
  selector: 'app-dashboard',
  templateUrl: './dashboard.component.html',
  styleUrls: ['./dashboard.component.scss'],
})
export class DashboardComponent implements OnInit {
  constructor(
    private utilisateurService: UtilisateurService,
    private store: Store<InformationUtilisateurState>,
    private sessionStorageService: SessionStorageService,
  ) { }
  ngOnInit(): void {
    const token: String = this.sessionStorageService.retrieve('token')
    if (token) {
      this.store.dispatch(loadLogged({ logged: true }))
    } else {
      this.store.dispatch(loadLogged({ logged: false }))
    }
    this.utilisateurService.RefreshAccueil().subscribe((data) => {
      this.chargerState(data)
    })
  }

  private chargerState(data: Utilisateur) {
    this.store.dispatch(loadListRole({ listRole: data.listRole }))
    this.store.dispatch(loadNbreImpayees({ nbreImpayees: data.nbreImpayees }))
    this.store.dispatch(
      loadNbreReclamEnCours({
        nbreReclamEnCours: data.nbreReclamEnCours,
      }),
    )
    this.store.dispatch(
      loadNbreReclamEnAnnul({
        nbreReclamEnAnnul: data.nbreReclamEnAnnul,
      }),
    )
    this.store.dispatch(
      loadNbreNotification({
        nbreNotification: data.nbreNotification,
      }),
    )
  }
}
