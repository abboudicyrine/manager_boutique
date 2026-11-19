import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { DividerModule } from 'primeng/divider';
import { LayoutService } from '../../core/layout/service/layout.service';
import { LanguageService } from '../../core/services/language.service';
import { AuthStore } from '../../core/auth/auth.store';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
    selector: 'app-settings',
    standalone: true,
    imports: [
        CommonModule,
        RouterModule,
        TranslateModule,
        CardModule,
        ButtonModule,
        DividerModule,
        PageHeaderComponent
    ],
    template: `
        <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen">
            <app-page-header 
                [title]="'settings.title' | translate" 
                [subtitle]="'settings.subtitle' | translate" />

            <div class="grid grid-cols-12 gap-6 lg:gap-8">
                <!-- Apparence Section -->
                <div class="col-span-12 md:col-span-6">
                    <p-card [header]="'settings.appearance.title' | translate" styleClass="h-full shadow-lg border-round-xl">
                        <div class="flex flex-col gap-4 mt-2">
                            <p class="text-sm text-onas-text-body">{{ 'settings.appearance.subtitle' | translate }}</p>
                            
                            <div class="flex items-center justify-between p-3 bg-onas-bg-soft rounded-lg border border-onas-border-card">
                                <span class="text-sm font-semibold">
                                    {{ 'settings.appearance.theme' | translate }}: 
                                    <span class="text-blue-600 font-bold ml-1">
                                        {{ (layoutService.isDarkTheme() ? 'settings.appearance.dark' : 'settings.appearance.light') | translate }}
                                    </span>
                                </span>
                                <button pButton 
                                    [label]="'settings.appearance.toggle_theme' | translate" 
                                    [icon]="layoutService.isDarkTheme() ? 'pi pi-sun' : 'pi pi-moon'" 
                                    [severity]="layoutService.isDarkTheme() ? 'secondary' : 'primary'"
                                    size="small"
                                    (click)="toggleDarkMode()">
                                </button>
                            </div>
                        </div>
                    </p-card>
                </div>

                <!-- Langue Section -->
                <div class="col-span-12 md:col-span-6">
                    <p-card [header]="'settings.language.title' | translate" styleClass="h-full shadow-lg border-round-xl">
                        <div class="flex flex-col gap-4 mt-2">
                            <p class="text-sm text-onas-text-body">{{ 'settings.language.subtitle' | translate }}</p>
                            
                            <div class="flex gap-3">
                                <button pButton 
                                    label="Français" 
                                    [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'"
                                    [text]="!languageService.isCurrent('fr')"
                                    class="flex-1 text-center justify-center"
                                    (click)="changeLang('fr')">
                                </button>
                                <button pButton 
                                    label="العربية" 
                                    [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'"
                                    [text]="!languageService.isCurrent('ar')"
                                    class="flex-1 font-arabic text-center justify-center"
                                    (click)="changeLang('ar')">
                                </button>
                            </div>
                        </div>
                    </p-card>
                </div>

                <!-- Compte Section -->
                <div class="col-span-12 md:col-span-6">
                    <p-card [header]="'settings.account.title' | translate" styleClass="h-full shadow-lg border-round-xl">
                        <div class="flex flex-col gap-4 mt-2">
                            <p class="text-sm text-onas-text-body">{{ 'settings.account.subtitle' | translate }}</p>
                            
                            <div class="flex flex-col sm:flex-row gap-3">
                                <button pButton 
                                    [label]="'settings.account.go_profile' | translate" 
                                    icon="pi pi-user"
                                    severity="secondary"
                                    routerLink="/profil"
                                    class="flex-1 text-center justify-center">
                                </button>
                                <button pButton 
                                    [label]="'settings.account.logout' | translate" 
                                    icon="pi pi-sign-out"
                                    severity="danger"
                                    (click)="logout()"
                                    class="flex-1 text-center justify-center">
                                </button>
                            </div>
                        </div>
                    </p-card>
                </div>

                <!-- Sécurité Section -->
                <div class="col-span-12 md:col-span-6">
                    <p-card [header]="'settings.security.title' | translate" styleClass="h-full shadow-lg border-round-xl">
                        <div class="flex flex-col gap-4 mt-2">
                            <p class="text-sm text-onas-text-body">{{ 'settings.security.subtitle' | translate }}</p>
                            
                            <button pButton 
                                [label]="'settings.security.change_password' | translate" 
                                icon="pi pi-lock"
                                severity="secondary"
                                routerLink="/profil"
                                class="w-full text-center justify-center">
                            </button>
                        </div>
                    </p-card>
                </div>
            </div>
        </div>
    `
})
export class Settings {
    layoutService = inject(LayoutService);
    languageService = inject(LanguageService);
    authStore = inject(AuthStore);

    toggleDarkMode() {
        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            darkTheme: !state.darkTheme
        }));
    }

    changeLang(lang: string) {
        this.languageService.setLanguage(lang);
    }

    logout() {
        this.authStore.logout();
    }
}
