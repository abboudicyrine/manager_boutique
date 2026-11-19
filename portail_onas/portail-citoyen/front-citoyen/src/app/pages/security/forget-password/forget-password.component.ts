import { Component, OnInit } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { NgxSpinnerService } from 'ngx-spinner';
import { ToastrService } from 'ngx-toastr';
import { Utilisateur } from 'src/app/model/utilisateur';
import { UtilisateurService } from 'src/app/services/utilisateur.service';

@Component({
  selector: 'app-forget-password',
  templateUrl: './forget-password.component.html',
  styleUrls: ['./forget-password.component.scss']
})
export class ForgetPasswordComponent implements OnInit {
  utilisateur: Utilisateur = {};
  isEnvoyer = false
  showPage: number = 1
  constructor(private utilisateurService: UtilisateurService, private toastr: ToastrService,
    private spinner: NgxSpinnerService, private translate: TranslateService) { }

  ngOnInit(): void {

  }

  ForgetPassword() {
    this.spinner.show()
    this.utilisateurService.MdpOublie(this.utilisateur).subscribe(data => {
      this.spinner.hide()
      this.isEnvoyer = true

    }, error => {
      this.spinner.hide()
      this.translate.get('error.msg-err-sys').subscribe((msg: string) => {
        this.toastr.error('', msg, {
          closeButton: true,
        });
      })
    });

  }

}
