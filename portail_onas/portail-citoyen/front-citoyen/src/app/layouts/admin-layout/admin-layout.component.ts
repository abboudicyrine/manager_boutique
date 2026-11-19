import { Component, OnInit } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { SessionStorageService } from 'ngx-webstorage';
import { environment } from 'src/environments/environment';

@Component({
  selector: 'app-admin-layout',
  templateUrl: './admin-layout.component.html',
  styleUrls: ['./admin-layout.component.scss']
})
export class AdminLayoutComponent implements OnInit {

  currentLang = '';

  constructor(private sessionStorageService: SessionStorageService, private translate: TranslateService) {
    this.translate.addLangs(['ar', 'fr']);
    this.translate.setDefaultLang('fr');
  }

  ngOnInit() {
    this.currentLang = this.translate.currentLang;
    this.translate.onLangChange.subscribe(event => {
      this.currentLang = event.lang;
      if (event.lang === 'ar') {
        document.getElementById("contentbody").style.direction = 'rtl';
        document.getElementById("police-add-btn").classList.remove('text-right');
        document.getElementById("langDropdown").classList.remove('dropdown-menu-right');
        document.getElementById("langDropdown").classList.add('dropdown-menu-left');
        document.getElementById("avatDropdown").classList.remove('dropdown-menu-right');
        document.getElementById("avatDropdown").classList.add('dropdown-menu-left');
        document.getElementById("langDropdown-mob").classList.remove('dropdown-menu-right');
        document.getElementById("langDropdown-mob").classList.add('dropdown-menu-left');
        document.getElementById("avatDropdown-mob").classList.remove('dropdown-menu-right');
        document.getElementById("avatDropdown-mob").classList.add('dropdown-menu-left');
        document.getElementById("avatardrop").style.direction = 'ltr';
        document.getElementById("lang-nav").style.direction = 'ltr';




      } else {
        document.getElementById("contentbody").style.removeProperty('direction');
        document.getElementById("police-add-btn").classList.add('text-right');
        document.getElementById("langDropdown").classList.remove('dropdown-menu-left');
        document.getElementById("langDropdown").classList.add('dropdown-menu-right');
        document.getElementById("avatDropdown").classList.remove('dropdown-menu-left');
        document.getElementById("avatDropdown").classList.add('dropdown-menu-right');
        document.getElementById("langDropdown-mob").classList.remove('dropdown-menu-left');
        document.getElementById("langDropdown-mob").classList.add('dropdown-menu-right');
        document.getElementById("avatDropdown-mob").classList.remove('dropdown-menu-left');
        document.getElementById("avatDropdown-mob").classList.add('dropdown-menu-right');
        document.getElementById("avatardrop").style.removeProperty('direction');
        document.getElementById("lang-nav").style.removeProperty('direction');

      }
    });

    if (!this.sessionStorageService.retrieve("lang")) {
      this.translate.use(environment.defaultLang);
      this.sessionStorageService.store("lang", environment.defaultLang);
    } else {
      this.translate.use(this.sessionStorageService.retrieve("lang"));
    }
    if (this.translate.currentLang === 'ar') {
      document.getElementById("contentbody").style.direction = 'rtl'
    } else {
      document.getElementById("contentbody").style.removeProperty('direction');
    }
  }



}
