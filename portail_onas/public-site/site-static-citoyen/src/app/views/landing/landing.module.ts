import { MatMenuModule } from '@angular/material/menu';

import { ScrollToDirective } from './helpers/scrollTo.directives';
import { WINDOW_PROVIDERS } from './helpers/window.helpers';
import { NgModule } from '@angular/core';
import { CommonModule } from '@angular/common';
import { NguCarouselModule } from "@ngu/carousel";
import { NgbModule } from '@ng-bootstrap/ng-bootstrap';
import { LandingRoutingModule } from './landing-routing.module';
import { FooterComponent } from './components/footer/footer.component';
import { FormsModule } from '@angular/forms';
import { HttpClient } from '@angular/common/http';
import { TranslateHttpLoader } from '@ngx-translate/http-loader';
import { TranslateLoader, TranslateModule } from '@ngx-translate/core';
import { AccordionModule } from 'primeng/accordion';

import { IntroAccueilComponent } from './components/intro-accueil/intro-accueil.component';
import { AccueilComponent } from './accueil/accueil.component';
import { FeaturesAccueilComponent } from './components/features-accueil/features-accueil.component';
import { ServicesCauroselAccueilComponent } from './components/services-caurosel-accueil/services-caurosel-accueil.component';
import { ContactFormAccueilComponent } from './components/contact-form-accueil/contact-form-accueil.component';
import { HeaderAccueilComponent } from './components/header-accueil/header-accueil.component';
import { FaqsAccueilComponent } from './components/faqs-accueil/faqs-accueil.component';
import { DropdownModule } from 'primeng/dropdown';
import { NgSelectModule } from '@ng-select/ng-select';
import { TarificationComponent } from './components/tarification/tarification.component';
import { MatIconModule } from '@angular/material/icon';
import { Page404notfoundComponent } from './components/page404notfound/page404notfound.component';

@NgModule({
  imports: [
    CommonModule,
    LandingRoutingModule,
    NguCarouselModule,
    NgbModule,
    DropdownModule,
    NgSelectModule,
    FormsModule,
    FormsModule,
    MatIconModule,
    MatMenuModule,
    AccordionModule,
    TranslateModule.forChild({
      defaultLanguage: 'fr',
      loader: {
        provide: TranslateLoader,
        useFactory: httpTranslateLoader,
        deps: [HttpClient]
      }
    })
  ],
  declarations: [
    FooterComponent,
    ScrollToDirective,
    AccueilComponent,
    IntroAccueilComponent,
    FeaturesAccueilComponent,
    ServicesCauroselAccueilComponent,
    ContactFormAccueilComponent,
    HeaderAccueilComponent,
    FaqsAccueilComponent,
    TarificationComponent,
    Page404notfoundComponent
  ],
  providers: [WINDOW_PROVIDERS]

  // exports: ScrollToDirective
})
export class LandingModule { }

export function httpTranslateLoader(http: HttpClient) {
  return new TranslateHttpLoader(http, './assets/i18n/', '.json');
}