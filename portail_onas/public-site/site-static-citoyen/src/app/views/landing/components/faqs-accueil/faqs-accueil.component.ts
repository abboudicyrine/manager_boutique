import { Component, OnInit } from '@angular/core';
import { SessionStorageService } from 'ngx-webstorage';
import { listPrestation } from 'src/app/shared/utils/listPrestations';

@Component({
  selector: 'app-faqs-accueil',
  templateUrl: './faqs-accueil.component.html',
  styleUrls: ['./faqs-accueil.component.scss']
})
export class FaqsAccueilComponent implements OnInit {

  listPrestationAff = listPrestation;
  currentLanguage: string;
  constructor(private sessionStorageService: SessionStorageService) { }

  ngOnInit(): void {
    this.currentLanguage = this.sessionStorageService.retrieve('lang');
  }

}
