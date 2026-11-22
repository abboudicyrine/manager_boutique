import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DividerModule } from 'primeng/divider';
import { TooltipModule } from 'primeng/tooltip';
import { TranslateModule } from '@ngx-translate/core';
import { LayoutService } from '../service/layout.service';
import { LanguageService } from '../../services/language.service';
import { AuthService } from '../../services/auth.service';

@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [CommonModule, RouterModule, ButtonModule, DividerModule, TooltipModule, TranslateModule],
    template: `
        <div class="layout-topbar">
            <div class="layout-topbar-logo-container">
                <button class="layout-menu-button layout-topbar-action" (click)="layoutService.onMenuToggle()" aria-label="Toggle Menu">
                    <i class="pi pi-bars"></i>
                </button>
                <a class="layout-topbar-logo flex items-center gap-2" routerLink="/dashboard">
                    <i class="pi pi-shop text-2xl text-emerald-600"></i>
                    <div class="flex flex-col leading-tight">
                        <span class="text-base font-bold text-slate-800 dark:text-slate-100">{{ 'brand.name' | translate }}</span>
                        <span class="text-xs text-emerald-600 dark:text-emerald-400 font-semibold">{{ 'brand.portal' | translate }}</span>
                    </div>
                </a>
            </div>

            <div class="layout-topbar-actions flex items-center gap-2">
                <!-- Language Switcher -->
                <div class="flex items-center gap-1 bg-slate-100 dark:bg-zinc-800 p-1 rounded-lg">
                    <button
                        pButton
                        label="FR"
                        size="small"
                        [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'"
                        [text]="!languageService.isCurrent('fr')"
                        (click)="changeLanguage('fr')"
                        class="text-xs font-bold px-2 py-1"
                    ></button>
                    <button
                        pButton
                        label="عربي"
                        size="small"
                        [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'"
                        [text]="!languageService.isCurrent('ar')"
                        (click)="changeLanguage('ar')"
                        class="text-xs font-bold px-2 py-1"
                    ></button>
                </div>

                <p-divider layout="vertical" styleClass="mx-1 !h-5"></p-divider>

                <!-- Dark/Light Mode -->
                <button
                    type="button"
                    class="layout-topbar-action"
                    (click)="layoutService.toggleDarkMode()"
                    [pTooltip]="layoutService.isDarkTheme() ? 'Mode Clair' : 'Mode Sombre'"
                    tooltipPosition="bottom"
                >
                    <i [ngClass]="layoutService.isDarkTheme() ? 'pi pi-sun' : 'pi pi-moon'"></i>
                </button>

                <!-- Profile Info -->
                <div class="flex items-center gap-2 px-2 py-1 rounded-lg hover:bg-slate-100 dark:hover:bg-zinc-800 cursor-pointer">
                    <div class="w-8 h-8 rounded-full bg-emerald-600 text-white flex items-center justify-center font-bold text-xs">
                        BA
                    </div>
                    <span class="hidden md:inline text-xs font-medium text-slate-700 dark:text-slate-200">
                        {{ authService.currentUser()?.nomComplet || 'Ma Boutique' }}
                    </span>
                </div>

                <!-- Logout Button -->
                <button
                    type="button"
                    class="layout-topbar-action text-red-600 dark:text-red-400 hover:bg-red-50 dark:hover:bg-red-950/40"
                    (click)="authService.logout()"
                    [pTooltip]="'common.logout' | translate"
                    tooltipPosition="bottom"
                >
                    <i class="pi pi-sign-out"></i>
                </button>
            </div>
        </div>
    `
})
export class AppTopbar {
    layoutService = inject(LayoutService);
    languageService = inject(LanguageService);
    authService = inject(AuthService);

    changeLanguage(lang: string) {
        this.languageService.setLanguage(lang);
    }
}
