import { Component, OnInit, OnDestroy } from '@angular/core';
import { Router } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { SessionStorageService } from 'ngx-webstorage';
import { environment } from 'src/environments/environment';

@Component({
  selector: 'app-auth-layout',
  templateUrl: './auth-layout.component.html',
  styleUrls: ['./auth-layout.component.scss']
})
export class AuthLayoutComponent implements OnInit, OnDestroy {
  test: Date = new Date();
  public isCollapsed = true;
  currentLang = '';

  constructor(private router: Router, private sessionStorageService: SessionStorageService, private translate: TranslateService) {
    this.translate.addLangs(['ar', 'fr']);
    this.translate.setDefaultLang('fr');
  }

  ngOnInit() {
    document.getElementsByTagName("html")[0].classList.add("auth-layout");
    document.getElementsByTagName("body")[0].classList.add("bg-default");

    this.router.events.subscribe((event) => {
      this.isCollapsed = true;
    });

    this.translate.onLangChange.subscribe(event => {
      this.currentLang = event.lang;
      this.applyLanguageSettings(event.lang);
    });

    const storedLang = this.sessionStorageService.retrieve("lang");
    const langToUse = storedLang || environment.defaultLang;
    this.translate.use(langToUse);
    this.sessionStorageService.store("lang", langToUse);
  }

  ngOnDestroy() {
    document.getElementsByTagName("html")[0].classList.remove("auth-layout");
    document.getElementsByTagName("body")[0].classList.remove("bg-default");
  }

  onChangeLang(selectedLangue: string) {
    this.translate.use(selectedLangue);
    this.sessionStorageService.store("lang", selectedLangue);
  }

  private applyLanguageSettings(lang: string): void {
    const contentbody = document.getElementById("contentbody");
    const langDropdown = document.getElementById("langDropdown");
    const avatDropdown = document.getElementById("avatDropdown");
    const langDropdownMob = document.getElementById("langDropdown-mob");
    const avatardrop = document.getElementById("avatardrop");
    const langNav = document.getElementById("lang-nav");

    if (lang === 'ar') {
      if (contentbody) contentbody.style.direction = 'rtl';
      if (langDropdown) langDropdown.classList.remove('dropdown-menu-right');
      if (langDropdown) langDropdown.classList.add('dropdown-menu-left');
      if (avatDropdown) avatDropdown.classList.remove('dropdown-menu-right');
      if (avatDropdown) avatDropdown.classList.add('dropdown-menu-left');
      if (langDropdownMob) langDropdownMob.classList.remove('dropdown-menu-right');
      if (langDropdownMob) langDropdownMob.classList.add('dropdown-menu-left');
      if (avatardrop) avatardrop.style.direction = 'ltr';
      if (langNav) langNav.style.direction = 'ltr';
    } else {
      if (contentbody) contentbody.style.removeProperty('direction');
      if (langDropdown) langDropdown.classList.remove('dropdown-menu-left');
      if (langDropdown) langDropdown.classList.add('dropdown-menu-right');
      if (avatDropdown) avatDropdown.classList.remove('dropdown-menu-left');
      if (avatDropdown) avatDropdown.classList.add('dropdown-menu-right');
      if (langDropdownMob) langDropdownMob.classList.remove('dropdown-menu-left');
      if (langDropdownMob) langDropdownMob.classList.add('dropdown-menu-right');
      if (avatardrop) avatardrop.style.removeProperty('direction');
      if (langNav) langNav.style.removeProperty('direction');
    }
  }
}
