import { Component, inject, signal, HostListener } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { LayoutService } from '../services/layout.service';
import { LanguageService, Language } from '../services/language.service';
import { ButtonModule } from 'primeng/button';
import { DrawerModule } from 'primeng/drawer';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';
import { ScrollToDirective } from '../../shared/directives/scroll-to.directive';
import { ConfiguratorComponent } from './configurator.component';

@Component({
    selector: 'app-header',
    standalone: true,
    imports: [CommonModule, TranslateModule, ButtonModule, DrawerModule, TooltipModule, DividerModule, ScrollToDirective, ConfiguratorComponent],
    template: `
        <header
            class="fixed top-0 left-0 right-0 z-[1000] transition-all duration-500"
            [ngClass]="{
                'py-3': !isScrolled(),
                'py-1.5': isScrolled()
            }"
        >
            <div class="container mx-auto px-4 lg:px-1">
                <nav
                    class="glass-panel-header px-5 py-3 flex items-center justify-between transition-all duration-300 relative"
                    [ngClass]="{
                        'rounded-[2rem] shadow-md border border-white/20 dark:border-white/10 bg-white/60 dark:bg-slate-900/60 backdrop-blur-xl': true,
                        'shadow-lg border-white/40 dark:border-white/20': isScrolled()
                    }"
                >
                    <!-- Left: Logo & Branding -->
                    <div class="flex-1">
                        <div class="inline-flex items-center gap-3 cursor-pointer group select-none max-w-[250px]" scrollTo="hero">
                            <!-- Logo Block -->
                            <div class="group-hover:scale-105 transition-all duration-500">
                                <img src="assets/images/onas-logo.png" alt="ONAS Logo" class="h-10 md:h-12 lg:h-14 w-auto object-contain" />
                            </div>

                            <!-- Text Branding Block -->
                            <div class="flex flex-col items-start justify-center leading-none gap-[2px]">
                                <!-- Brand Name: Hero Element -->
                                <span class="text-[28px] md:text-[20px] font-black text-onas-primary dark:text-onas-primary tracking-tighter leading-none">
                                    {{ 'common.brand_name' | translate }}
                                </span>

                                <!-- Office Subtitle: Compact Medium Weight -->
                                <span class="text-[11px] md:text-[9px] text-onas-text-body dark:text-slate-300 font-medium leading-tight whitespace-nowrap">
                                    {{ 'common.brand_office' | translate }}
                                </span>
                                <!-- Republic Line: Secondary Metadata (TOP) -->
                                <span class="hidden sm:block text-[8px] md:text-[9px] text-slate-500 dark:text-slate-500 font-medium  tracking-[0.15em] opacity-60">
                                    {{ 'common.brand_republic' | translate }}
                                </span>
                            </div>
                        </div>
                    </div>

                    <!-- Center: Navigation Links (Desktop) -->
                    <div class="hidden lg:flex items-center bg-onas-bg-soft/50 dark:bg-slate-800/50 backdrop-blur-xl px-2 py-1.5 rounded-full border border-onas-border-card/50 shadow-sm ring-1 ring-black/5 mx-4">
                        @for (item of menuItems; track item.id) {
                            <a
                                [scrollTo]="item.id"
                                class="px-5 py-2 text-[13px] font-black text-onas-text-body hover:text-onas-primary transition-all duration-500 rounded-full hover:bg-white dark:hover:bg-slate-900 whitespace-nowrap cursor-pointer tracking-wide uppercase"
                            >
                                {{ item.label | translate }}
                            </a>
                        }
                    </div>

                    <!-- Right: Actions -->
                    <div class="flex-1 flex items-center justify-end gap-3 md:gap-4">
                        <!-- Desktop Action Pill (Exact Match to front-onas-site) -->
                        <div class="hidden md:flex items-center bg-onas-ui-bg-pill/80 dark:bg-slate-800/80 backdrop-blur-xl px-2 py-1.5 rounded-[20px] border border-onas-ui-border-hover/50 dark:border-slate-700 shadow-sm ring-1 ring-black/5 gap-1">
                            <!-- Language Switcher Group -->
                            <div class="flex gap-0.5 bg-black/5 dark:bg-white/5 p-1 rounded-[14px]">
                                <button
                                    (click)="setLanguage('fr')"
                                    class="px-3 py-1.5 rounded-[10px] text-[10px] font-black transition-all duration-300"
                                    [ngClass]="currentLang() === 'fr' ? 'bg-onas-primary text-white shadow-md' : 'text-onas-text-muted hover:bg-white/50 dark:hover:bg-slate-700 cursor-pointer'"
                                >
                                    FR
                                </button>
                                <button
                                    (click)="setLanguage('ar')"
                                    class="px-3 py-1.5 rounded-[10px] text-[10px] font-black transition-all duration-300"
                                    [ngClass]="currentLang() === 'ar' ? 'bg-onas-primary text-white shadow-md' : 'text-onas-text-muted hover:bg-white/50 dark:hover:bg-slate-700 cursor-pointer'"
                                >
                                    AR
                                </button>
                            </div>

                            <p-divider layout="vertical" styleClass="!mx-1 !h-4 border-onas-border-card/50"></p-divider>

                            <!-- Dark Mode Toggle -->
                            <button
                                type="button"
                                (click)="toggleDarkMode()"
                                class="w-10 h-10 inline-flex items-center justify-center text-onas-primary dark:text-onas-primary rounded-[14px] hover:bg-white dark:hover:bg-slate-900 hover:text-onas-primary transition-all duration-300 group cursor-pointer"
                                [pTooltip]="'Mode Dark/Light'"
                                tooltipPosition="bottom"
                            >
                                <i [class]="'pi text-lg group-hover:scale-110 transition-transform ' + (isDarkTheme() ? 'pi-moon' : 'pi-sun')"></i>
                            </button>

                            <!-- Theme Configurator Trigger -->
                            <div class="relative configurator-trigger">
                               <!--  <button
                                    (click)="toggleConfigurator($event)"
                                    class="w-10 h-10 inline-flex items-center justify-center text-onas-primary dark:text-onas-primary rounded-[14px] hover:bg-white dark:hover:bg-slate-900 hover:text-onas-primary transition-all duration-300 group cursor-pointer"
                                    [pTooltip]="'Personnaliser le thème'"
                                    tooltipPosition="bottom"
                                >
                                    <i class="pi pi-palette text-lg group-hover:rotate-12 transition-transform"></i>
                                </button> -->
                                <app-configurator [ngClass]="{ '!block': configuratorVisible() }"></app-configurator>
                            </div>
                        </div>

                        <!-- Mobile Action Items (Condensed & Dark Mode Friendly) -->
                        <div class="flex md:hidden items-center gap-2">
                            <button (click)="toggleDarkMode()" class="w-11 h-11 flex items-center justify-center rounded-full bg-white dark:bg-slate-800 text-onas-primary border border-onas-border-card/50 shadow-sm active:scale-95 transition-all">
                                <i [class]="'pi ' + (isDarkTheme() ? 'pi-moon' : 'pi-sun')"></i>
                            </button>

                            <button
                                (click)="sidebarVisible = true"
                                class="w-11 h-11 flex items-center justify-center rounded-full bg-onas-primary text-white shadow-xl shadow-onas-primary/20 hover:scale-110 active:scale-95 transition-all duration-500"
                            >
                                <i class="pi pi-bars text-lg"></i>
                            </button>
                        </div>
                    </div>
                </nav>
            </div>

            <!-- Mobile Drawer (Sidebar) -->
            <p-drawer
                [(visible)]="sidebarVisible"
                [position]="isRTL() ? 'right' : 'left'"
                [baseZIndex]="10000"
                [appendTo]="'body'"
                [blockScroll]="true"
                styleClass="!w-[85vw] sm:!w-[360px] !bg-white/95 dark:!bg-slate-900/95 !backdrop-blur-xl !border-none !shadow-2xl !rounded-r-[32px] rtl:!rounded-r-none rtl:!rounded-l-[32px]"
                maskStyleClass="!bg-slate-900/40 !backdrop-blur-sm"
            >
                <ng-template pTemplate="header">
                    <div class="flex items-center justify-between w-full pt-4 pb-2">
                        <div class="flex items-center gap-3">
                            <div class="bg-white p-1.5 rounded-xl shadow-sm border border-black/5 ring-1 ring-black/5">
                                <img src="assets/images/onas-logo.png" alt="ONAS" class="h-8 w-auto" />
                            </div>
                            <div class="flex flex-col leading-tight text-start">
                                <span class="text-onas-primary font-black text-xl tracking-tight">{{ 'common.brand_name' | translate }}</span>
                                <span class="text-[9px] text-onas-text-muted font-bold uppercase tracking-wider">{{ 'common.brand_office' | translate }}</span>
                            </div>
                        </div>
                    </div>
                </ng-template>

                <div class="flex flex-col justify-between min-h-[calc(100vh-120px)]">
                    <!-- Menu Items -->
                    <div class="flex flex-col gap-2.5 mt-4">
                        @for (item of menuItems; track item.id) {
                            <div
                                (click)="onMobileMenuClick(item.id)"
                                class="group relative flex items-center gap-4 h-14 px-6 rounded-3xl text-onas-text-body transition-all duration-300 cursor-pointer border border-transparent"
                                [ngClass]="{
                                    'bg-onas-primary/10 text-onas-primary font-black shadow-sm': activeSection() === item.id,
                                    'hover:bg-slate-50 dark:hover:bg-white/5 font-bold': activeSection() !== item.id
                                }"
                            >
                                <!-- Active Indicator Bar -->
                                @if (activeSection() === item.id) {
                                    <div class="absolute left-0 top-1/2 -translate-y-1/2 w-1.5 h-6 bg-onas-primary rounded-r-full"></div>
                                }

                                <i [class]="'pi ' + item.icon + ' text-lg transition-transform group-hover:scale-110'" [ngClass]="activeSection() === item.id ? 'text-onas-primary' : 'text-onas-text-muted'"></i>
                                <span class="tracking-wide uppercase text-[13px]">{{ item.label | translate }}</span>
                            </div>
                        }
                    </div>

                    <!-- Footer Area with Language Switcher -->
                    <div class="mt-8 pb-6">
                        <div class="p-6 bg-onas-bg-soft/50 dark:bg-white/5 rounded-[32px] border border-onas-border-card/50 shadow-sm backdrop-blur-md">
                            <h4 class="text-[10px] font-black text-onas-text-muted uppercase tracking-[0.2em] mb-4 text-center">{{ 'config_theme_style' | translate }}</h4>

                            <!-- Mobile Lang Switcher (Sakai Style) -->
                            <div class="flex gap-1.5 p-1.5 bg-white/50 dark:bg-slate-900/50 rounded-[24px] border border-onas-border-card/30 shadow-inner">
                                <button
                                    (click)="setLanguage('fr')"
                                    class="flex-1 py-3 rounded-[18px] text-[11px] font-black transition-all duration-500"
                                    [ngClass]="currentLang() === 'fr' ? 'bg-onas-primary text-white shadow-lg' : 'text-onas-text-muted hover:bg-white dark:hover:bg-white/5'"
                                >
                                    FRANÇAIS
                                </button>
                                <button
                                    (click)="setLanguage('ar')"
                                    class="flex-1 py-3 rounded-[18px] text-[11px] font-black transition-all duration-500"
                                    [ngClass]="currentLang() === 'ar' ? 'bg-onas-primary text-white shadow-lg' : 'text-onas-text-muted hover:bg-white dark:hover:bg-white/5'"
                                >
                                    العربية
                                </button>
                            </div>

                            <!-- Powered By -->
                            <div class="mt-8 pt-8 border-t border-onas-border-card/30 flex items-center justify-center gap-3 opacity-60">
                                <span class="text-[9px] font-bold text-onas-text-muted uppercase tracking-widest">Powered by</span>
                                <img src="assets/images/arabsoft-logo.png" alt="ArabSoft" class="h-3 w-auto grayscale" />
                            </div>
                        </div>
                    </div>
                </div>
            </p-drawer>
        </header>
    `,
    styles: [
        `
            :host {
                display: block;
            }
            :host ::ng-deep .p-drawer {
                pointer-events: auto !important;
            }
            :host ::ng-deep .p-drawer-mask {
                z-index: 9999 !important;
            }
        `
    ]
})
export class HeaderComponent {
    private languageService = inject(LanguageService);
    private layoutService = inject(LayoutService);

    sidebarVisible = false;
    configuratorVisible = signal(false);
    isScrolled = signal(false);
    activeSection = signal<string>('hero');

    isRTL = this.layoutService.isRTL;
    isDarkTheme = this.layoutService.isDarkTheme;
    currentLang = this.languageService.currentLang;

    menuItems = [
        { label: 'header_menu_accueil', id: 'hero', icon: 'pi-home' },
        { label: 'header_menu_presentation', id: 'about-wrap', icon: 'pi-info-circle' },
        { label: 'header_menu_nos_service', id: 'services-wrap', icon: 'pi-cog' },
        { label: 'header_menu_tarification', id: 'tarification-wrap', icon: 'pi-money-bill' },
        { label: 'header_menu_nous_contacter', id: 'contact', icon: 'pi-envelope' }
    ];

    @HostListener('window:scroll', [])
    onWindowScroll() {
        this.isScrolled.set(window.scrollY > 20);

        // Update active section based on scroll position
        const scrollPos = window.scrollY + 120;
        for (const item of this.menuItems) {
            const element = document.getElementById(item.id);
            if (element) {
                const top = element.offsetTop;
                const height = element.offsetHeight;
                if (scrollPos >= top && scrollPos < top + height) {
                    this.activeSection.set(item.id);
                }
            }
        }
    }

    @HostListener('document:click', ['$event'])
    onDocumentClick(event: MouseEvent) {
        const target = event.target as HTMLElement;
        if (!target.closest('.configurator-trigger')) {
            this.configuratorVisible.set(false);
        }
    }

    toggleConfigurator(event: MouseEvent) {
        event.stopPropagation();
        this.configuratorVisible.update((v) => !v);
    }

    setLanguage(lang: Language) {
        this.languageService.setLanguage(lang);
        this.sidebarVisible = false;
    }

    toggleDarkMode() {
        this.layoutService.toggleDarkMode();
    }

    onMobileMenuClick(id: string) {
        // 1. Update active section
        this.activeSection.set(id);

        // 2. Close sidebar immediately
        this.sidebarVisible = false;

        // 3. Short delay for animation then scroll
        setTimeout(() => {
            const element = document.getElementById(id);
            if (element) {
                const headerOffset = 100;
                const elementPosition = element.getBoundingClientRect().top;
                const offsetPosition = elementPosition + window.pageYOffset - headerOffset;

                window.scrollTo({
                    top: offsetPosition,
                    behavior: 'smooth'
                });
            }
        }, 350);
    }
}
