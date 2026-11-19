import { Component, OnInit, ElementRef } from '@angular/core'
import {
  Location,
  LocationStrategy,
  PathLocationStrategy,
} from '@angular/common'
import { Router } from '@angular/router'
import { SessionStorageService } from 'ngx-webstorage'
import { Utilisateur } from 'src/app/model/utilisateur'
import { TranslateService } from '@ngx-translate/core'
import { Store, select } from '@ngrx/store'
import { InformationUtilisateurState } from 'src/app/store/informationUtilisateurState'
import {
  loadListRole,
  loadLogged,
  loadNbreImpayees,
  loadNbreNotification,
  loadNbreReclamEnAnnul,
  loadNbreReclamEnCours,
} from 'src/app/store/actions'
import { Observable } from 'rxjs'
import { getLogged } from 'src/app/store/selectors'
import { UtilsService } from 'src/app/services/Utils/utils.service'
import { ConfigService } from 'src/app/services/Utils/config.service'


@Component({
  selector: 'app-navbar',
  templateUrl: './navbar.component.html',
  styleUrls: ['./navbar.component.scss'],
})
export class NavbarComponent implements OnInit {
  public focus
  public listTitles: any[]
  public location: Location
  retrievedUser: Utilisateur = {}
  currentUser: Utilisateur = {}
  public isCollapsed = true
  public menuItems: any[]
  currentlang: string
  landingUrl: string;
  logged$: Observable<boolean> = this.store.pipe(select(getLogged))
  constructor(
    location: Location,
    private element: ElementRef,
    private router: Router,
    private sessionStorageService: SessionStorageService,
    private utilsService: UtilsService,
    public translate: TranslateService,
    private store: Store<InformationUtilisateurState>,
    private configService: ConfigService
  ) {
    this.location = location
  }

  ngOnInit() {
    this.retrievedUser = this.sessionStorageService.retrieve('utilisateur')
    if (!this.retrievedUser) {
      this.currentUser = {}
    } else {
      this.currentUser = this.retrievedUser
    }
    this.currentlang = this.translate.currentLang
    // URL front_web
    this.configService.getConfig().subscribe(config => {
      this.landingUrl = config.landingUrl;
      console.log(this.openExternalUrl);
    });
  }


  logout() {
    this.sessionStorageService.retrieve('lang');
    this.utilsService.clearExcept('lang');
    this.resetState()
    this.router.navigate(['security/login'])

  }

  private resetState() {
    this.store.dispatch(loadListRole({ listRole: [] }))
    this.store.dispatch(loadNbreImpayees({ nbreImpayees: 0 }))
    this.store.dispatch(
      loadNbreReclamEnCours({
        nbreReclamEnCours: 0,
      }),
    )
    this.store.dispatch(
      loadNbreReclamEnAnnul({
        nbreReclamEnAnnul: 0,
      }),
    )
    this.store.dispatch(
      loadNbreNotification({
        nbreNotification: 0,
      }),
    )
    this.store.dispatch(
      loadLogged({
        logged: false,
      }),
    )
  }

  onChangeLang(selectedLangue) {
    console.log(selectedLangue)
    this.currentlang = selectedLangue
    this.translate.use(selectedLangue)
    this.sessionStorageService.store('lang', selectedLangue)
    location.reload();
  }
  openExternalUrl(event: Event) {
    /*   const externalUrl = 'http://localhost:4100/#/landing/accueil'; */
    const externalUrl = this.landingUrl +'#/landing/accueil';
    if (externalUrl.startsWith('http')) {
      // Open the external URL in the same browser tab
      window.location.href = externalUrl;
    } else {
      // Navigate internally if it's an Angular route
      this.router.navigateByUrl('/dashboard');
    }
  }
}
