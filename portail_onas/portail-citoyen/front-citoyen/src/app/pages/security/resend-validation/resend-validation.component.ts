import { Component, OnInit } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { NgxSpinnerService } from 'ngx-spinner';
import { ToastrService } from 'ngx-toastr';
import { Utilisateur } from 'src/app/model/utilisateur';
import { UtilisateurService } from 'src/app/services/utilisateur.service';

@Component({
  selector: 'app-resend-validation',
  templateUrl: './resend-validation.component.html',
  styleUrls: ['./resend-validation.component.scss']
})
export class ResendValidationComponent implements OnInit {
  utilisateur: Utilisateur = {};
  isEnvoyer = false
  ResponseMsg: string
  showPage: number = 1
  constructor(private _utilisateurService: UtilisateurService, private toastr: ToastrService,
    private spinner: NgxSpinnerService, private translate: TranslateService) { }

  ngOnInit(): void {
  }


  sendValidation() {
    this.spinner.show()
    this._utilisateurService.ReenvoiMailValidation(this.utilisateur).subscribe((data: any) => {
      console.log(data)
      if (data.exceptMessage) {
        this.ResponseMsg = data.exceptMessage
        this.spinner.hide()
      } else {
        this.isEnvoyer = true
        this.spinner.hide()
      }


    }, error => {
      this.spinner.hide()
      this.translate.get('error.msg-err-sys').subscribe((msg: string) => {
        this.toastr.error('', msg);
      })
    });
  }

}
