import { SharedAnimations } from 'src/app/shared/animations/shared-animations'
import { Component, OnInit, ViewChild } from '@angular/core'
import { NgForm } from '@angular/forms'
import { listArrondissement } from 'src/app/shared/utils/listArrondissements'
import { NgbTypeahead } from '@ng-bootstrap/ng-bootstrap'
import { TranslateService } from '@ngx-translate/core'
import { SessionStorageService } from 'ngx-webstorage'
@Component({
  selector: 'app-contact-form-accueil',
  templateUrl: './contact-form-accueil.component.html',
  styleUrls: ['./contact-form-accueil.component.scss'],
  animations: [SharedAnimations],
})
export class ContactFormAccueilComponent implements OnInit {
  private formValues = {
    email: null,
    name: null,
    subject: null,
    message: null,
  }
  staticAlertClosed: true
  error = null
  success: any = null
  selectedDirectionObjet: any = {}

  directionGenerales: Array<any> = listArrondissement
  removeDuplicatesArrayByDirection: Array<any> = []

  selectedDirectionGenerale: string
  filtredDG: any[]
  currentLanguage: string
  constructor(private sessionStorageService: SessionStorageService) { }

  ngOnInit() {
    this.removeDuplicatesArrayByDirection = this.removeDuplicates(
      this.directionGenerales,
      'Direction',
    );
    this.retrieveValue();
    console.log(this.currentLanguage);

  }


  removeDuplicates(myArray, Prop) {
    return myArray.filter((obj, pos, arr) => {
      return arr.map((mapObj) => mapObj[Prop]).indexOf(obj[Prop]) === pos
    })
  }

  searchByDirection(e) {
    this.retrieveValue();
    this.filtredDG = this.directionGenerales.filter(
      (elm) =>
        elm.Direction === e.Direction && elm.Arrondissement !== 'Direction',
    );
    this.selectedDirectionObjet = this.directionGenerales.filter((elm) => elm.Direction === e.Direction && elm.Arrondissement === 'Direction')[0]
  }
  retrieveValue() {
    this.currentLanguage = this.sessionStorageService.retrieve('lang');
  }

  getDirAttribute(): string {
    // Check if ngModel is null and current language is Arabic
    if (!this.selectedDirectionObjet.fax && this.currentLanguage === 'ar') {
      return 'rtl';
    } else {
      return 'ltr';
    }
  }
}
