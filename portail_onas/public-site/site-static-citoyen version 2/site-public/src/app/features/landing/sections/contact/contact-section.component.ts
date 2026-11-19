import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { DirectionSearchComponent } from './components/direction-search.component';
import { ContactInfoCardComponent } from './components/contact-info-card.component';

@Component({
    selector: 'app-contact-section',
    standalone: true,
    imports: [CommonModule, TranslateModule, DirectionSearchComponent, ContactInfoCardComponent],
    template: `
        <section id="contact" class="section-container relative overflow-hidden">
            <!-- Background Decorative Elements -->
            <div class="absolute top-0 end-0 w-1/3 h-1/3 bg-onas-primary/5 rounded-full blur-[120px] -me-20 -mt-20"></div>
            <div class="absolute bottom-0 start-0 w-1/3 h-1/3 bg-onas-accent/5 rounded-full blur-[120px] -ms-20 -mb-20"></div>

            <div class="relative z-10">
                <!-- Section Header -->
                <div class="text-center max-w-4xl mx-auto mb-20 lg:mb-28">
                    <span class="section-header-badge">
                        {{ 'header_menu_nous_contacter' | translate }}
                    </span>
                    <h2 class="section-title">
                        {{ 'contact.title' | translate }}
                    </h2>
                    <div class="onas-divider mx-auto"></div>
                    <p class="section-subtitle mx-auto">
                        {{ 'contact.subtitle' | translate }}
                    </p>
                </div>

                <!-- Professional Information Cards -->
                <div class="grid grid-cols-1 md:grid-cols-2 gap-10 lg:gap-16 mb-24 lg:mb-32">
                    <!-- Siège Social -->
                    <div class="group">
                        <app-contact-info-card
                            [title]="'footer.address_label' | translate"
                            [details]="{
                                address: '32, Rue Hédi Nouira, 1001 Tunis',
                                phone: '+216 71 343 200',
                                fax: '+216 71 343 200',
                                email: 'contact@onas.nat.tn'
                            }"
                        >
                        </app-contact-info-card>
                    </div>

                    <!-- Relations Citoyen / 1820 -->
                    <div class="group">
                        <div
                            class="glass-card p-10 md:p-14 h-full border-none ring-1 ring-onas-border-card/30 hover:ring-onas-accent/40 transition-all duration-700 flex flex-col justify-between overflow-hidden relative shadow-2xl hover:shadow-[0_30px_70px_rgba(0,166,81,0.15)]"
                        >
                            <!-- Background Decoration -->
                            <div class="absolute -top-20 -end-20 w-60 h-60 bg-onas-accent/5 rounded-full blur-3xl group-hover:bg-onas-accent/10 transition-all duration-1000"></div>

                            <div class="relative z-10">
                                <div
                                    class="w-20 h-20 rounded-3xl bg-onas-accent/10 text-onas-accent flex items-center justify-center mb-10 group-hover:scale-110 group-hover:rotate-6 transition-all duration-500 shadow-inner border border-onas-accent/5"
                                >
                                    <i class="pi pi-phone text-4xl"></i>
                                </div>

                                <h3 class="text-3xl font-black text-onas-text-title mb-6 leading-tight tracking-tight">
                                    {{ 'contact.customer_service' | translate }}
                                </h3>
                                <p class="text-onas-text-body text-xl font-medium leading-relaxed mb-10 opacity-80">
                                    {{ 'contact.customer_service_desc' | translate }}
                                </p>
                            </div>

                            <div
                                class="mt-auto flex items-center justify-between p-8 bg-onas-bg-soft/80 dark:bg-slate-800/80 rounded-[2rem] border border-onas-border-card/50 group-hover:border-onas-accent/30 transition-all duration-700 shadow-sm relative z-10"
                            >
                                <div class="flex flex-col">
                                    <span class="text-[11px] font-black text-onas-text-muted uppercase tracking-[0.25em] mb-2">{{ 'contact_green_number' | translate }}</span>
                                    <span class="text-5xl font-black text-onas-accent tracking-tighter leading-none drop-shadow-md">1820</span>
                                </div>
                                <div class="h-16 w-[2px] bg-onas-border-card/50 mx-6"></div>
                                <div class="flex flex-col items-end">
                                    <span class="text-[11px] font-black text-onas-text-muted uppercase tracking-[0.25em] mb-2">{{ 'contact_availability' | translate }}</span>
                                    <span class="text-sm font-black text-onas-text-body tracking-wide">{{ 'contact_24h7j' | translate }}</span>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>

                <!-- Regional Directions Section -->
                <div class="max-w-6xl mx-auto">
                    <div class="flex flex-col lg:flex-row items-center justify-between gap-10 mb-16">
                        <div class="max-w-2xl lg:max-w-none">
                            <h3 class="text-5xl font-black text-onas-text-title mb-8 lg:whitespace-nowrap">
                                {{ 'contact.search.title' | translate }}
                            </h3>
                            <p class="text-onas-text-body font-medium">
                                {{ 'contact.search.subtitle' | translate }}
                            </p>
                        </div>
                        <div class="w-full lg:w-72 h-[2px] bg-gradient-to-r from-onas-primary/20 via-onas-primary to-transparent hidden lg:block"></div>
                    </div>

                    <div class="animate-in fade-in duration-1000">
                        <app-direction-search></app-direction-search>
                    </div>
                </div>
            </div>
        </section>
    `
})
export class ContactSectionComponent { }
