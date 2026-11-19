import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { DividerModule } from 'primeng/divider';
import { RouterModule } from '@angular/router';

@Component({
    standalone: true,
    selector: 'app-footer',
    imports: [CommonModule, TranslateModule, DividerModule, RouterModule],
    template: `
    <footer class="layout-footer 
    mx-4 md:mx-6 xl:mx-8 
    mb-6 mt-8
    w-auto
    border-t border-onas-border-subtle/50 
    bg-onas-bg-card/80 
    backdrop-blur-md 
    rounded-[2rem] 
    overflow-hidden 
    shadow-xl
    border border-onas-border-card">
        <!-- Inner container aligned with dashboard content with extra breathing space -->
        <div class="max-w-[1600px] w-full mx-auto 
            pt-24 pb-14 
            px-6 md:px-8 lg:px-12 xl:px-16">
            
            <!-- 3 Balanced Columns Grid -->
            <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-16 lg:gap-24 xl:gap-32 mb-20">
                
                <!-- Column 1: ONAS Identity -->
                <div class="flex flex-col gap-8">
                    <div class="flex items-center gap-4">
                        <div class="bg-onas-ui-hover p-2.5 rounded-2xl shadow-sm border border-onas-ui-border-hover flex-shrink-0">
                            <img src="/assets/images/onas-logo.png" alt="ONAS Logo" class="h-11 w-auto" />
                        </div>
                        <div class="flex flex-col min-w-0 text-start">
                            <span class="text-2xl font-black text-onas-text-title tracking-tight leading-none uppercase">{{ 'common.brand_name' | translate }}
</span>
                            <span class="text-[9px] sm:text-[10px] text-onas-text-muted-alt font-bold uppercase tracking-[0.15em] mt-1.5 leading-tight"> {{ 'common.brand_office' | translate }}
</span>
                        </div>
                    </div>
                    
                    <p class="text-[15px] text-onas-text-body leading-relaxed font-medium max-w-sm">
                        {{ 'footer.description' | translate }}
                    </p>
                    
                    <div class="flex gap-3">
                        <a href="https://www.facebook.com/ONASTUNISIE" target="_blank" class="social-icon-btn"><i class="pi pi-facebook"></i></a>
                        <a href="https://twitter.com" target="_blank" class="social-icon-btn"><i class="pi pi-twitter"></i></a>
                        <a href="https://youtube.com" target="_blank" class="social-icon-btn"><i class="pi pi-youtube"></i></a>
                    </div>
                </div>

                <!-- Column 2: Navigation Rapide -->
                <div class="flex flex-col gap-8">
                    <h3 class="footer-title">
                        <span class="title-line"></span>
                        {{ 'footer.navigation' | translate }}
                    </h3>
                    <ul class="flex flex-col gap-5">
                        <li><a [routerLink]="['/dashboard']" class="footer-link">
                            <i class="pi pi-chevron-right rtl:rotate-180"></i>
                            {{ 'menu.dashboard' | translate }}
                        </a></li>
                        <li><a [routerLink]="['/citoyens']" class="footer-link">
                            <i class="pi pi-chevron-right rtl:rotate-180"></i>
                            {{ 'menu.citoyens' | translate }}
                        </a></li>
                        <li><a [routerLink]="['/demandes-branchement']" class="footer-link">
                            <i class="pi pi-chevron-right rtl:rotate-180"></i>
                            {{ 'menu.demandesBranchement' | translate }}
                        </a></li>
                        <li><a [routerLink]="['/paiements']" class="footer-link">
                            <i class="pi pi-chevron-right rtl:rotate-180"></i>
                            {{ 'menu.paiements' | translate }}
                        </a></li>
                    </ul>
                </div>

              <!-- Column 3: Contact & Support -->
<div class="flex flex-col gap-8 md:col-span-2 lg:col-span-1">
    <h3 class="footer-title">
        <span class="title-line"></span>
        {{ 'footer.contact' | translate }}
    </h3>

    <div class="flex flex-col gap-5">

        <!-- Address Card -->
        <div class="contact-card w-full">
            <div class="card-icon shrink-0">
                <i class="pi pi-map-marker"></i>
            </div>

            <div class="flex flex-col min-w-0">
                <span class="card-label">
                    {{ 'footer.address_label' | translate }}
                </span>

                <span class="card-value text-base leading-6">
                    32, Rue Hédi Nouira, 1001 Tunis
                </span>
            </div>
        </div>

        <!-- Phone Card -->
        <a href="tel:+21671343200"
           class="contact-card interactive w-full">
            
            <div class="card-icon shrink-0">
                <i class="pi pi-phone"></i>
            </div>

            <div class="flex flex-col min-w-0 flex-1">
                <span class="card-label">
                    {{ 'footer.phone_label' | translate }}
                </span>

                <span class="card-value text-lg font-bold tracking-wide">
                    +216 71 343 200
                </span>
            </div>
        </a>

        <!-- Email Card -->
        <a href="mailto:contact@onas.nat.tn"
           class="contact-card interactive w-full">

            <div class="card-icon shrink-0">
                <i class="pi pi-envelope"></i>
            </div>

            <div class="flex flex-col min-w-0 flex-1">
                <span class="card-label">
                    {{ 'footer.email_label' | translate }}
                </span>

                <span class="card-value text-sm md:text-base break-all">
                    contact@onas.nat.tn
                </span>
            </div>
        </a>

    </div>
</div>
            </div>

            <p-divider styleClass="!opacity-10 border-onas-border-card mb-10" />

            <!-- Bottom Legal Bar -->
            <div class="flex flex-col lg:flex-row justify-between items-center gap-10">
                <div class="flex flex-col lg:flex-row items-center gap-6 lg:gap-12">
                    <div class="flex items-center gap-4 text-[11px] font-black text-onas-text-muted uppercase tracking-[0.2em]">
                        <span>&copy; 2026 ONAS TUNISIE</span>
                        <span class="hidden lg:inline-block w-1.5 h-1.5 rounded-full bg-onas-bg-soft"></span>
                        <span class="bg-onas-ui-hover/50 text-onas-ui-text-accent px-3 py-1.5 rounded-full text-[9px] border border-onas-ui-border-hover/50">GOLD VERSION 1.3</span>
                    </div>
                    
                    <div class="flex gap-8">
                        <span class="legal-text">{{ 'footer.privacy' | translate }}</span>
                        <span class="legal-text">{{ 'footer.accessibility' | translate }}</span>
                    </div>
                </div>
                
                <div class="flex items-center gap-4">
                    <span class="text-[10px] font-black text-onas-text-muted uppercase tracking-[0.2em] opacity-80">Propulsé par</span>
                    <div class="flex items-center bg-onas-bg-soft/80 px-4 py-2.5 rounded-xl border border-onas-border-card/50 group transition-all hover:bg-white dark:hover:bg-zinc-800">
                        <img src="/assets/images/arabsoft-logo.png" alt="ArabSoft" class="h-4 w-auto grayscale opacity-50 group-hover:opacity-100 group-hover:grayscale-0 transition-all duration-500" />
                    </div>
                </div>
            </div>
        </div>
    </footer>`
})
export class AppFooter { }
