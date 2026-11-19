import { Component, input, inject } from '@angular/core';
import { CommonModule, Location } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';

@Component({
    selector: 'app-under-construction',
    standalone: true,
    imports: [CommonModule, RouterModule, TranslateModule, ButtonModule],
    template: `
        <div class="flex flex-col items-center justify-center min-h-[70vh] p-4 sm:p-6 text-center animate-fadein" [dir]="isRTL ? 'rtl' : 'ltr'">
            <div class="max-w-xl w-full bg-onas-bg-card border border-onas-border-card/60 rounded-3xl p-8 sm:p-12 shadow-xl shadow-slate-200/50 dark:shadow-none transition-all duration-300">
                
                <!-- Premium Icon Badge -->
                <div class="relative flex items-center justify-center w-20 h-20 mx-auto mb-6">
                    <div class="w-20 h-20 bg-amber-500/10 dark:bg-amber-500/20 text-amber-600 dark:text-amber-400 rounded-2xl flex items-center justify-center border border-amber-500/20 shadow-sm">
                        <i class="pi pi-compass text-3xl sm:text-4xl"></i>
                    </div>
                </div>

                <!-- Title -->
                <h2 class="text-2xl sm:text-3xl font-black text-onas-text-title mb-4 tracking-tight leading-snug">
                    {{ titleKey() | translate }}
                </h2>

                <!-- Explanatory Message -->
                <p class="text-sm sm:text-base text-onas-text-body font-medium mb-3 leading-relaxed max-w-md mx-auto">
                    {{ messageKey() | translate }}
                </p>

                <!-- Secondary Text -->
                @if (secondaryMessageKey()) {
                    <p class="text-xs sm:text-sm text-onas-text-muted font-normal mb-8">
                        {{ secondaryMessageKey() | translate }}
                    </p>
                }

                <!-- Back Button -->
                <div class="flex justify-center">
                    <button 
                        pButton 
                        type="button"
                        [label]="backLabelKey() | translate" 
                        [icon]="isRTL ? 'pi pi-arrow-right' : 'pi pi-arrow-left'"
                        [iconPos]="isRTL ? 'right' : 'left'"
                        (click)="goBack()"
                        styleClass="p-button-primary rounded-xl px-7 py-3 shadow-md font-bold text-xs sm:text-sm tracking-wide active:scale-95 transition-all">
                    </button>
                </div>
            </div>
        </div>
    `,
    styles: [`
        :host {
            display: block;
            width: 100%;
        }

        .animate-fadein {
            animation: fadeIn 0.6s cubic-bezier(0.16, 1, 0.3, 1) forwards;
        }

        @keyframes fadeIn {
            from {
                opacity: 0;
                transform: translateY(20px);
            }
            to {
                opacity: 1;
                transform: translateY(0);
            }
        }
    `]
})
export class UnderConstructionComponent {
    private readonly router = inject(Router);
    private readonly location = inject(Location);

    titleKey = input<string>('common.under_construction.title');
    messageKey = input<string>('common.under_construction.message');
    secondaryMessageKey = input<string>('common.under_construction.secondary_message');
    backRoute = input<string>('/dashboard');
    backLabelKey = input<string>('common.under_construction.back_dashboard');

    get isRTL(): boolean {
        return document.documentElement.dir === 'rtl';
    }

    goBack(): void {
        if (window.history.length > 2) {
            this.location.back();
        } else {
            this.router.navigate([this.backRoute()]);
        }
    }
}
