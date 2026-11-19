import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { HeroComponent } from './sections/hero/hero.component';
import { AboutComponent } from './sections/about/about.component';
import { ServicesCarouselComponent } from './sections/services/services-carousel.component';
import { TarificationComponent } from './sections/tarification/tarification.component';
import { FaqComponent } from './sections/faq/faq.component';
import { ContactSectionComponent } from './sections/contact/contact-section.component';
import { AiChatbotComponent } from '../../shared/ai';

@Component({
    selector: 'app-landing-page',
    standalone: true,
    imports: [CommonModule, TranslateModule, HeroComponent, AboutComponent, ServicesCarouselComponent, TarificationComponent, FaqComponent, ContactSectionComponent, AiChatbotComponent],
    template: `
        <div class="landing-content">
            <!-- Phase 4: Hero Section -->
            <app-hero></app-hero>

            <!-- Phase 5: Presentation & Missions Section -->
            <app-about></app-about>

            <!-- Phase 6: Services Section (Our Centers) -->
            <app-services-carousel></app-services-carousel>

            <!-- Phase 7: Tarification Section -->
            <app-tarification></app-tarification>

            <!-- Phase 7b: FAQ Section -->
            <app-faq></app-faq>

            <!-- Phase 8: Contact Section -->
            <app-contact-section></app-contact-section>

            <!-- AI Chatbot Integration (Step 2) -->
           <!--  <app-ai-chatbot></app-ai-chatbot> -->
        </div>
    `
})
export class LandingPageComponent { }
