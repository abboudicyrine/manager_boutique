import { Component, HostListener, signal, inject, PLATFORM_ID } from '@angular/core';
import { CommonModule, isPlatformBrowser } from '@angular/common';
import { animate, style, transition, trigger } from '@angular/animations';
import { TranslateModule } from '@ngx-translate/core';
import { TooltipModule } from 'primeng/tooltip';
import { LayoutService } from '../../../core/services/layout.service';

@Component({
    selector: 'app-floating-actions',
    standalone: true,
    imports: [CommonModule, TranslateModule, TooltipModule],
    template: `
        <div class="fixed bottom-6 !right-6 !left-auto flex flex-col items-end gap-3 z-[1100] pointer-events-none" role="complementary" aria-label="Actions flottantes">
            <!-- NUMÉRO VERT BUTTON -->
            <div class="flex items-center gap-3 pointer-events-auto group" dir="ltr" style="z-index: 1070;">
                <!-- Label: Permanent on Desktop, Compact on Mobile -->
                <!-- Visual Order: [Label] [Number] [Icon] always -->
                <div
                    class="hidden md:flex bg-white dark:bg-slate-900 border border-green-200 dark:border-white/10 shadow-lg px-4 h-12 rounded-full items-center gap-3 transform transition-all duration-300 hover:scale-105 hover:shadow-xl group-hover:translate-x-[-4px]"
                >
                    <span class="text-xs md:text-sm font-bold text-gray-800 dark:text-slate-100 whitespace-nowrap">
                        {{ 'contact_green_number' | translate }}
                    </span>
                    <span class="text-sm md:text-base font-extrabold text-[#16a34a] dark:text-green-400">1820</span>
                </div>

                <!-- Mobile Compact Label -->
                <div class="flex md:hidden bg-white dark:bg-slate-900 border border-green-200 dark:border-white/10 shadow-md px-3 h-8 rounded-full items-center">
                    <span class="text-[10px] font-extrabold text-[#16a34a] dark:text-green-400">1820</span>
                </div>

                <!-- Floating Phone Button -->
                <a
                    href="tel:1820"
                    class="relative flex items-center justify-center w-14 h-14 md:w-16 md:h-16 bg-[#16a34a] text-white rounded-full shadow-2xl transform transition-all duration-300 hover:scale-110 active:scale-95 hover:bg-green-700 animate-soft-pulse focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-green-400/50"
                    [pTooltip]="'contact_green_number' | translate"
                    tooltipPosition="left"
                    aria-label="Appeler le Numéro Vert 1820"
                >
                    <i class="pi pi-phone text-xl md:text-2xl"></i>
                    <span class="absolute inset-0 rounded-full bg-green-400 opacity-30 animate-ping pointer-events-none" style="animation-duration: 3s;"></span>
                </a>
            </div>

            <!-- SCROLL TO TOP BUTTON -->
            <button
                *ngIf="showScrollTop()"
                (click)="scrollToTop()"
                [@fadeInScale]
                type="button"
                class="pointer-events-auto flex items-center justify-center w-12 h-12 md:w-14 md:h-14 bg-[#004A99] text-white rounded-full shadow-xl transform transition-all duration-300 hover:scale-110 active:scale-95 hover:bg-[#1d7fb0] focus-visible:outline-none focus-visible:ring-4 focus-visible:ring-sky-400/50"
                [pTooltip]="'global_scroll_down' | translate"
                tooltipPosition="left"
                aria-label="Retour en haut de la page"
                style="z-index: 1080;"
            >
                <i class="pi pi-chevron-up text-lg md:text-xl font-bold"></i>
            </button>
        </div>
    `,
    styles: [
        `
            :host {
                display: block;
            }
            @keyframes softPulse {
                0% {
                    box-shadow: 0 0 0 0 rgba(22, 163, 74, 0.6);
                }
                70% {
                    box-shadow: 0 0 0 15px rgba(22, 163, 74, 0);
                }
                100% {
                    box-shadow: 0 0 0 0 rgba(22, 163, 74, 0);
                }
            }
            .animate-soft-pulse {
                animation: softPulse 3s infinite;
            }
            @media (prefers-reduced-motion: reduce) {
                .animate-soft-pulse,
                .animate-ping,
                .transition-all {
                    animation: none !important;
                    transition: none !important;
                }
            }
        `
    ],
    animations: [
        trigger('fadeInScale', [
            transition(':enter', [style({ opacity: 0, transform: 'scale(0.5) translateY(20px)' }), animate('400ms cubic-bezier(0.34, 1.56, 0.64, 1)', style({ opacity: 1, transform: 'scale(1) translateY(0)' }))]),
            transition(':leave', [animate('250ms ease-in', style({ opacity: 0, transform: 'scale(0.5) translateY(20px)' }))])
        ])
    ]
})
export class FloatingActionsComponent {
    private platformId = inject(PLATFORM_ID);
    public layoutService = inject(LayoutService);
    showScrollTop = signal(false);

    @HostListener('window:scroll', [])
    onWindowScroll() {
        if (isPlatformBrowser(this.platformId)) {
            this.showScrollTop.set(window.scrollY > 300);
        }
    }

    scrollToTop() {
        if (isPlatformBrowser(this.platformId)) {
            window.scrollTo({
                top: 0,
                behavior: 'smooth'
            });
        }
    }
}
