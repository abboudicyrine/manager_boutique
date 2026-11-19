import {
  Component,
  OnInit,
  HostListener,
  HostBinding,
  Inject,
  Input
} from "@angular/core";
import { DOCUMENT } from "@angular/common";
import { WINDOW_PROVIDERS, WINDOW } from "../../helpers/window.helpers";
import { TranslateService } from "@ngx-translate/core";
import { LocalStorageService, SessionStorageService } from "ngx-webstorage";

@Component({
  selector: "app-header-accueil",
  templateUrl: "./header-accueil.component.html",
  styleUrls: ["./header-accueil.component.scss"]
})
export class HeaderAccueilComponent implements OnInit {
  isFixed: boolean = false;
  currentlang: string;
  public isCollapsed = true;
  isDropdownOpen: boolean = false;
  logoImagePath: string = "./assets/images/landing/lOGO_d/logo_onas_white.png"; // Initial image path

  constructor(
    @Inject(DOCUMENT) private document: Document,
    @Inject(WINDOW) private window: Window,
    public translate: TranslateService,
    private storage: LocalStorageService,
    private sessionStorageService: SessionStorageService,
  ) { }

  ngOnInit() {
    this.currentlang = this.translate.currentLang
  }
  @HostListener("window:scroll", [])
  onWindowScroll() {
    const scrollY = window.scrollY || document.documentElement.scrollTop;
    this.isFixed = scrollY > 100; // Adjust the scroll threshold as needed
        // Change the logo image path when scrolling
        if (this.isFixed) {
          this.logoImagePath = "./assets/images/landing/lOGO_d/logo_onas_blue.png"; // Path to the alternative image
        } else {
          this.logoImagePath = "./assets/images/landing/lOGO_d/logo_onas_white.png"; // Restore the original image path
        }
  }

  @HostBinding("class.menu-opened") menuOpened = false;

  toggleMenu() {
    this.menuOpened = !this.menuOpened;
  }
  hidemenu() {
    this.menuOpened = false;
  }
  toggleDropdown() {
    this.isDropdownOpen = !this.isDropdownOpen;
  }
  onChangeLang(selectedLangue) {
    console.log(selectedLangue)
    this.currentlang = selectedLangue
    this.translate.use(selectedLangue)
    this.sessionStorageService.store('lang', selectedLangue)
    location.reload();
  }


}
