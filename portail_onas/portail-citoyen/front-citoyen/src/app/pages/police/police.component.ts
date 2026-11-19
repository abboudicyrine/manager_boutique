import { Component, OnInit, Input } from "@angular/core";
import { Router } from "@angular/router";
import { ModalDismissReasons, NgbModal } from "@ng-bootstrap/ng-bootstrap";
import { TranslateService } from "@ngx-translate/core";
import { ToastrService } from "ngx-toastr";
import { SessionStorageService } from "ngx-webstorage";
import { HistoRoleClient } from "src/app/model/historoleclient";
import { HistoroleclientService } from "src/app/services/historoleclient.service";
import { UtilisateurService } from "src/app/services/utilisateur.service";
import { getListRole } from "src/app/store/selectors";
import { Observable } from "rxjs";
import { Store, select } from "@ngrx/store";
import { InformationUtilisateurState } from "src/app/store/informationUtilisateurState";
import { Utilisateur } from "src/app/model/utilisateur";
import {
  loadListRole,
  loadNbreImpayees,
  loadNbreNotification,
  loadNbreReclamEnAnnul,
  loadNbreReclamEnCours,
} from "src/app/store/actions";

@Component({
  selector: "app-police",
  templateUrl: "./police.component.html",
  styleUrls: ["./police.component.scss"],
})
export class PoliceComponent implements OnInit {
  historoleList$: Observable<HistoRoleClient[]> = this.store.pipe(
    select(getListRole)
  );
  closeResult: string;
  histoRoleClient: HistoRoleClient = { typeReference: "1" };
  selectedContrat: HistoRoleClient = {};

  constructor(
    private modalService: NgbModal,
    private histoClientService: HistoroleclientService,
    private router: Router,
    private utilisateurService: UtilisateurService,
    private toastr: ToastrService,
    private sessionStorageService: SessionStorageService,
    private translate: TranslateService,
    private store: Store<InformationUtilisateurState>
  ) {}

  ngOnInit(): void {}

  goToHisto(idPdl) {
    console.log(idPdl);
    this.router.navigate(["/accueil/histo/" + idPdl]);
  }

  ajouterContrat() {
    this.utilisateurService
      .AddContrat(this.histoRoleClient)
      .subscribe((data: any) => {
        if (data.except == null) {
          const utilisateur: Utilisateur = data.utilisateur;
          console.log(utilisateur);
          this.chargerState(utilisateur);
          this.translate
            .get("succes.msg-suc-add-cont")
            .subscribe((msg: string) => {
              this.toastr.success("", msg, {
                timeOut: 5000,
                closeButton: true,
                progressBar: true,
              });
            });
          this.histoRoleClient = {};
        } else {
          this.toastr.warning("", data.except, {
            timeOut: 5000,
            closeButton: true,
            progressBar: true,
          });
          this.histoRoleClient = {};
        }
      });
  }

  enleverContrat() {
    console.log(this.selectedContrat);
    this.utilisateurService.EnleverContrat(this.selectedContrat).subscribe(
      (data: any) => {
        const utilisateur: Utilisateur = data.utilisateur;
        this.chargerState(utilisateur);
        this.translate
          .get("succes.msg-suc-del-cont")
          .subscribe((msg: string) => {
            this.toastr.success("", msg, {
              timeOut: 5000,
              closeButton: true,
              progressBar: true,
            });
          });
      },
      (error) => {
        this.translate.get("error.msg-err-sys").subscribe((msg: string) => {
          this.toastr.error("", msg, {
            timeOut: 5000,
            closeButton: true,
            progressBar: true,
          });
        });
      }
    );
  }

  /*modal action*/
  open(content, type, modalDimension, police) {
    if (content._declarationTContainer.localNames[0] === "delete") {
      this.selectedContrat = police;
    }
    if (modalDimension === "sm" && type === "modal_mini") {
      this.modalService
        .open(content, {
          windowClass: "modal-mini",
          size: "sm",
          centered: true,
        })
        .result.then(
          (result) => {
            this.closeResult = "Closed with: $result";
          },
          (reason) => {
            this.closeResult = "Dismissed $this.getDismissReason(reason)";
          }
        );
    } else if (modalDimension === "" && type === "Notification") {
      this.modalService
        .open(content, { windowClass: "modal-danger", centered: true })
        .result.then(
          (result) => {
            this.closeResult = "Closed with: $result";
          },
          (reason) => {
            this.closeResult = "Dismissed $this.getDismissReason(reason)";
          }
        );
    } else {
      this.modalService.open(content, { centered: true }).result.then(
        (result) => {
          this.closeResult = "Closed with: $result";
        },
        (reason) => {
          this.closeResult = "Dismissed $this.getDismissReason(reason)";
        }
      );
    }
  }

  getDismissReason(reason: any): string {
    if (reason === ModalDismissReasons.ESC) {
      return "by pressing ESC";
    } else if (reason === ModalDismissReasons.BACKDROP_CLICK) {
      return "by clicking on a backdrop";
    } else {
      return "with: $reason";
    }
  }

  private chargerState(data: Utilisateur) {
    this.store.dispatch(loadListRole({ listRole: data.listRole }));
    this.store.dispatch(loadNbreImpayees({ nbreImpayees: data.nbreImpayees }));
    this.store.dispatch(
      loadNbreReclamEnCours({
        nbreReclamEnCours: data.nbreReclamEnCours,
      })
    );
    this.store.dispatch(
      loadNbreReclamEnAnnul({
        nbreReclamEnAnnul: data.nbreReclamEnAnnul,
      })
    );
    this.store.dispatch(
      loadNbreNotification({
        nbreNotification: data.nbreNotification,
      })
    );
  }
}
