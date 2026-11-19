import { Component, OnInit, ViewChild } from '@angular/core'
import { MatPaginator } from '@angular/material/paginator'
import { ActivatedRoute, ParamMap, Router } from '@angular/router'
import { NgxSpinnerService } from 'ngx-spinner'
import { Facture } from 'src/app/model/facture'
import { HistoReclamation } from 'src/app/model/historeclamation'
import { HistoRoleClient } from 'src/app/model/historoleclient'
import { PointsDeComptage } from 'src/app/model/pointsdecomptage'
import { MatTableDataSource } from '@angular/material/table';
import { PointsdecomptageService } from 'src/app/services/pointsdecomptage.service'
import { InformationUtilisateurState } from 'src/app/store/informationUtilisateurState'
import { Store } from '@ngrx/store'
import { UtilisateurService } from 'src/app/services/utilisateur.service'
import { Utilisateur } from 'src/app/model/utilisateur'
import { loadListRole, loadNbreImpayees, loadNbreNotification, loadNbreReclamEnAnnul, loadNbreReclamEnCours } from 'src/app/store/actions'

@Component({
  selector: 'app-historique',
  templateUrl: './historique.component.html',
  styleUrls: ['./historique.component.scss'],
})
export class HistoriqueComponent implements OnInit {
  @ViewChild(MatPaginator) paginator: MatPaginator;
  histoRoleClient: HistoRoleClient = new HistoRoleClient()
  idContrat: string
  listFactures: Facture[] = []
  listDossiers: HistoReclamation[] = []
  pointsDeComptage: PointsDeComptage
  dataSourceFacture = new MatTableDataSource<Facture>;
  dataSourceListDossiers = new MatTableDataSource<HistoReclamation>;
  displayedColumnsHisFac: string[] = ['idFactBase', 'type', 'dateOff', 'mntHTFormated', 'mntTVAFormated', 'mntTTCFormated', 'mntRSTFormated'];
  displayedColumnsHistRec: string[] = ['numero', 'type', 'datecreation', 'etapeencours'];
  numberToFormat: number = 600.9;
  contratSonede:boolean = true;
  constructor(
    private pointdecomptageService: PointsdecomptageService,
    private router: Router,
    private route: ActivatedRoute,
    private spinner: NgxSpinnerService,
    private store: Store<InformationUtilisateurState>,
    private utilisateurService: UtilisateurService,
  ) { }

  ngOnInit(): void {
    this.utilisateurService.RefreshAccueil().subscribe((data) => {
      this.chargerState(data)
    })
    this.route.paramMap.subscribe((params: ParamMap) => {
      this.idContrat = params.get('id')
      console.log("histo_client",this.histoRoleClient)
      this.spinner.show()
      this.pointdecomptageService
        .GetByIdWithAllDetails2(this.idContrat)
        .subscribe((data: PointsDeComptage) => {
          console.log(data)
          this.pointsDeComptage = data
          this.contratSonede = this.pointsDeComptage.abonnement.idBase.startsWith("SND");
          console.log("contratSonede", this.contratSonede)
          this.listFactures = data.listFacture
          this.listDossiers = data.listHistoReclamation
          this.dataSourceFacture = new MatTableDataSource<Facture>(this.listFactures); // Assign MatTableDataSource
          this.dataSourceFacture.paginator = this.paginator; // Set paginator for MatTableDataSource
          this.dataSourceListDossiers = new MatTableDataSource<HistoReclamation>(this.listDossiers); // Assign MatTableDataSource
          this.dataSourceListDossiers.paginator = this.paginator; // Set paginator for MatTableDataSource
          this.spinner.hide()
        })
    })
    console.log(this.listFactures);

  }

  ngAfterViewInit() {
    this.dataSourceFacture.paginator = this.paginator;
  }
  backClicked() {
    this.router.navigate(['/accueil/dashboard'])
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
