import { Component, OnInit } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { NgxSpinnerService } from 'ngx-spinner';
import { ToastrService } from 'ngx-toastr';
import { Utilisateur } from 'src/app/model/utilisateur';
import { UtilisateurService } from 'src/app/services/utilisateur.service';
import { Location } from '@angular/common';


@Component({
  selector: 'app-change-password',
  templateUrl: './change-password.component.html',
  styleUrls: ['./change-password.component.scss']
})
export class ChangePasswordComponent implements OnInit {
  utilisateur: Utilisateur = {}
  mdp2: string
  validMdp: boolean
  fieldType: boolean
  idchng: string
  cle: string
  showPage: number = 1
  constructor(private router: Router, private utilisateurService: UtilisateurService,
    private spinner: NgxSpinnerService, private toastr: ToastrService, private translate: TranslateService,
    private activateRoute: ActivatedRoute, private location: Location) {
    this.activateRoute.queryParams.subscribe(params => {
      this.idchng = params['idchng'];
      this.cle = params['cle'];
      if (this.idchng && this.idchng !== "" && this.cle && this.cle !== "") {
        this.location.replaceState(this.location.path().split('?')[0], '');
      }
    });
  }

  ngOnInit(): void {
  }

  changePassword() {
    this.spinner.show()
    this.utilisateur.idString = this.idchng;
    this.utilisateur.cle = this.cle;
    this.utilisateurService.ChangePasswd(this.utilisateur).subscribe(data => {
      this.spinner.hide()
      this.translate.get('succes.msg-suc-mdp-changer').subscribe((msg: string) => {
        this.toastr.success(msg, '');
      })
      this.router.navigate(['/security/login'])

    }, error => {
      this.spinner.hide()
      this.translate.get('error.msg-err-chng-mdp').subscribe((msg: string) => {
        this.toastr.error('', msg);
      })
    });
  }


  backToLogin() {
    this.router.navigate(['/security/login']);
  }

  validConfirmPassword(event) {
    if (this.utilisateur.mdp == event) {
      this.validMdp = true;
    } else {
      this.validMdp = false;
    }
  }

  toggleFieldTextType() {
    this.fieldType = !this.fieldType;
  }


}
