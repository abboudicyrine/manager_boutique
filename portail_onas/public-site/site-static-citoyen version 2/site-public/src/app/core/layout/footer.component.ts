import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { DividerModule } from 'primeng/divider';
import { ScrollToDirective } from '../../shared/directives/scroll-to.directive';

@Component({
    selector: 'app-footer',
    standalone: true,
    imports: [CommonModule, TranslateModule, DividerModule, ScrollToDirective],
    template: `
        <footer class="relative mt-20 pb-10 overflow-hidden">
            <!-- Main Content Container with Premium Background -->
            <div class="container mx-auto px-4 lg:px-8">
                <div class="glass-card !rounded-[3rem] p-12 lg:p-20 shadow-2xl border-none ring-1 ring-onas-border-card/50 relative overflow-hidden">
                    <!-- Background Decoration -->
                    <div class="absolute -bottom-24 -start-24 w-96 h-96 bg-onas-primary/5 rounded-full blur-[120px]"></div>
                    <div class="absolute -top-24 -end-24 w-96 h-96 bg-onas-accent/5 rounded-full blur-[120px]"></div>

                    <div class="relative z-10">
                        <div class="grid grid-cols-1 lg:grid-cols-12 gap-16 lg:gap-24">
                            <!-- Column 1: Identity & Social (4/12) -->
                            <div class="lg:col-span-5 space-y-12">
                                <div class="flex items-center gap-5">
                                    <div class="bg-white p-3 rounded-2xl shadow-xl ring-1 ring-black/5 flex-shrink-0">
                                        <img src="assets/images/onas-logo.png" alt="ONAS Logo" class="h-14 w-auto" />
                                    </div>
                                    <div class="flex flex-col text-start">
                                        <span class="text-4xl font-black text-onas-text-title tracking-tighter leading-none uppercase">ONAS</span>
                                        <span class="text-[10px] text-onas-text-muted font-black uppercase tracking-[0.3em] mt-3 opacity-80">Office National de l'Assainissement</span>
                                    </div>
                                </div>

                                <p class="text-onas-text-body text-xl font-medium leading-relaxed max-w-md opacity-90">
                                    {{ 'footer.description' | translate }}
                                </p>

                                <div class="flex gap-5">
                                    <a
                                        href="https://www.facebook.com/ONASTUNISIE/"
                                        target="_blank"
                                        class="w-14 h-14 rounded-2xl bg-onas-bg-soft dark:bg-slate-800 flex items-center justify-center text-onas-text-muted hover:bg-onas-primary hover:text-white transition-all duration-500 border border-onas-border-card/50 shadow-sm hover:shadow-onas-primary/20 hover:-translate-y-1"
                                    >
                                        <i class="pi pi-facebook text-2xl"></i>
                                    </a>
                                    <a
                                        href="https://www.youtube.com/"
                                        target="_blank"
                                        class="w-14 h-14 rounded-2xl bg-onas-bg-soft dark:bg-slate-800 flex items-center justify-center text-onas-text-muted hover:bg-red-600 hover:text-white transition-all duration-500 border border-onas-border-card/50 shadow-sm hover:shadow-red-600/20 hover:-translate-y-1"
                                    >
                                        <i class="pi pi-youtube text-2xl"></i>
                                    </a>
                                    <a
                                        href="http://www.onas.nat.tn/"
                                        target="_blank"
                                        class="w-14 h-14 rounded-2xl bg-onas-bg-soft dark:bg-slate-800 flex items-center justify-center text-onas-text-muted hover:bg-onas-primary hover:text-white transition-all duration-500 border border-onas-border-card/50 shadow-sm hover:shadow-onas-primary/20 hover:-translate-y-1"
                                    >
                                        <i class="pi pi-globe text-2xl"></i>
                                    </a>
                                </div>
                            </div>

                            <!-- Column 2: Quick Links (3/12) -->
                            <div class="lg:col-span-3 space-y-10">
                                <h3 class="footer-title">
                                    <span class="title-line"></span>
                                    {{ 'footer.navigation' | translate }}
                                </h3>
                                <ul class="flex flex-col gap-6">
                                    <li>
                                        <a href="#" scrollTo="hero" class="footer-link group">
                                            <i class="pi pi-chevron-right rtl:rotate-180 text-[10px] text-onas-primary transition-transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1"></i>
                                            {{ 'header_menu_accueil' | translate }}
                                        </a>
                                    </li>
                                    <li>
                                        <a href="#" scrollTo="about-wrap" class="footer-link group">
                                            <i class="pi pi-chevron-right rtl:rotate-180 text-[10px] text-onas-primary transition-transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1"></i>
                                            {{ 'header_menu_presentation' | translate }}
                                        </a>
                                    </li>
                                    <li>
                                        <a href="#" scrollTo="services-wrap" class="footer-link group">
                                            <i class="pi pi-chevron-right rtl:rotate-180 text-[10px] text-onas-primary transition-transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1"></i>
                                            {{ 'header_menu_nos_service' | translate }}
                                        </a>
                                    </li>
                                    <li>
                                        <a href="#" scrollTo="tarification-wrap" class="footer-link group">
                                            <i class="pi pi-chevron-right rtl:rotate-180 text-[10px] text-onas-primary transition-transform group-hover:translate-x-1 rtl:group-hover:-translate-x-1"></i>
                                            {{ 'header_menu_tarification' | translate }}
                                        </a>
                                    </li>
                                </ul>
                            </div>

                            <!-- Column 3: Contact (4/12) -->
                            <div class="lg:col-span-4 space-y-10">
                                <h3 class="footer-title">
                                    <span class="title-line"></span>
                                    {{ 'footer.contact' | translate }}
                                </h3>
                                <div class="flex flex-col gap-6">
                                    <!-- HQ Address -->
                                    <div class="flex gap-5 p-6 rounded-3xl bg-onas-bg-soft/50 dark:bg-slate-800/50 border border-onas-border-card/30">
                                        <div class="w-12 h-12 rounded-2xl bg-onas-primary/10 text-onas-primary flex items-center justify-center shrink-0">
                                            <i class="pi pi-map-marker text-xl"></i>
                                        </div>
                                        <div class="flex flex-col">
                                            <span class="text-[10px] font-black text-onas-text-muted uppercase tracking-[0.2em] mb-1">{{ 'footer.address_label' | translate }}</span>
                                            <span class="text-onas-text-title font-bold leading-snug">32, Rue Hédi Nouira, 1001 Tunis</span>
                                        </div>
                                    </div>

                                    <!-- Customer Service 1820 -->
                                    <a href="tel:1820" class="flex items-center justify-between p-6 rounded-3xl bg-onas-accent text-white shadow-xl shadow-onas-accent/20 hover:scale-[1.02] transition-all duration-300 group">
                                        <div class="flex gap-5">
                                            <div class="w-12 h-12 rounded-2xl bg-white/20 flex items-center justify-center shrink-0 group-hover:scale-110 transition-transform">
                                                <i class="pi pi-phone text-xl"></i>
                                            </div>
                                            <div class="flex flex-col">
                                                <span class="text-[10px] font-black text-white/70 uppercase tracking-[0.2em] mb-1">{{ 'footer.phone_label' | translate }}</span>
                                                <span class="text-3xl font-black tracking-tighter leading-none">1820</span>
                                            </div>
                                        </div>
                                        <i class="pi pi-arrow-right rtl:rotate-180 text-white/50 group-hover:translate-x-2 rtl:group-hover:-translate-x-2 transition-transform"></i>
                                    </a>

                                    <!-- Official Email -->
                                    <a href="mailto:contact@onas.nat.tn" class="flex gap-5 p-6 rounded-3xl bg-onas-bg-soft/50 dark:bg-slate-800/50 border border-onas-border-card/30 hover:shadow-md transition-all group">
                                        <div class="w-12 h-12 rounded-2xl bg-onas-accent/10 text-onas-accent flex items-center justify-center shrink-0 group-hover:scale-110 transition-transform">
                                            <i class="pi pi-envelope text-xl"></i>
                                        </div>
                                        <div class="flex flex-col overflow-hidden">
                                            <span class="text-[10px] font-black text-onas-text-muted uppercase tracking-[0.2em] mb-1">{{ 'footer.email_label' | translate }}</span>
                                            <span class="text-onas-text-title font-bold break-all">contact&#64;onas.nat.tn</span>
                                        </div>
                                    </a>
                                </div>
                            </div>
                        </div>

                        <p-divider styleClass="!opacity-10 border-onas-border-card my-16" />

                        <!-- Bottom Bar -->
                        <div class="flex flex-col lg:flex-row justify-between items-center gap-10">
                            <div class="flex flex-col md:flex-row items-center gap-6 lg:gap-10">
                                <div class="flex items-center gap-4 text-[10px] font-black text-onas-text-muted uppercase tracking-[0.2em]">
                                    <span>&copy; 2026 ONAS TUNISIE</span>
                                    <span class="hidden md:inline-block w-1.5 h-1.5 rounded-full bg-onas-bg-soft"></span>
                                    <span>{{ 'footer_rights_reserved' | translate }}</span>
                                </div>

                                <div class="flex gap-8">
                                    <span class="text-[10px] font-black text-onas-text-muted hover:text-onas-primary cursor-pointer transition-colors uppercase tracking-widest">{{ 'footer.privacy' | translate }}</span>
                                    <span class="text-[10px] font-black text-onas-text-muted hover:text-onas-primary cursor-pointer transition-colors uppercase tracking-widest">{{ 'footer.accessibility' | translate }}</span>
                                </div>
                            </div>

                            <div class="flex items-center gap-4">
                                <span class="text-[10px] font-black text-onas-text-muted uppercase tracking-[0.2em] opacity-80">{{ 'footer_powered_by' | translate }}</span>
                                <div class="bg-onas-bg-soft/80 dark:bg-slate-800/80 px-4 py-2.5 rounded-xl border border-onas-border-card/50 grayscale opacity-60 hover:grayscale-0 hover:opacity-100 transition-all duration-500">
                                    <img src="assets/images/arabsoft-logo.png" alt="ArabSoft" class="h-4 w-auto" />
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </footer>
    `
})
export class FooterComponent {}
