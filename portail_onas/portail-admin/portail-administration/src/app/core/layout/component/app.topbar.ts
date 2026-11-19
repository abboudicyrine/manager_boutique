import { Component, ElementRef, inject, OnDestroy, OnInit } from '@angular/core';
import { MenuItem } from 'primeng/api';
import { RouterModule } from '@angular/router';
import { CommonModule } from '@angular/common';
import { StyleClassModule } from 'primeng/styleclass';
import { AppConfigurator } from './app.configurator';
import { LayoutService } from '@/app/core/layout/service/layout.service';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { MenuModule } from 'primeng/menu';
import { TooltipModule } from 'primeng/tooltip';
import { DividerModule } from 'primeng/divider';
import { BadgeModule } from 'primeng/badge';
import { AuthStore } from '../../auth/auth.store';
import { LanguageService } from '../../services/language.service';

@Component({
    selector: 'app-topbar',
    standalone: true,
    imports: [RouterModule, CommonModule, StyleClassModule, AppConfigurator, TranslateModule, ButtonModule, MenuModule, TooltipModule, DividerModule, BadgeModule],
    template: ` <div class="layout-topbar">
        <div class="layout-topbar-logo-container">
         
            <a class="layout-topbar-logo gap-2 md:gap-3" routerLink="/dashboard">
  <img
    src="/assets/images/onas-logo.png"
    alt="ONAS Logo"
    class="h-8 md:h-10 w-auto shrink-0"
  />

  <div class="flex flex-col justify-center leading-tight min-w-0">
    <span class="text-sm md:text-base font-extrabold tracking-tight text-onas-ui-text-accent " [ngStyle]='{ color: "#1E3A8A" }'>
      {{ 'common.brand_name' | translate }} 
    </span>

    <span class="text-[10px] md:text-xs font-medium text-onas-text-muted truncate max-w-[180px] md:max-w-[280px]">
      {{ 'common.brand_office' | translate }}
    </span>
  </div>
</a>

            <button class="layout-menu-button layout-topbar-action" (click)="layoutService.onMenuToggle()">
                <i class="pi pi-bars"></i>
            </button>
        </div>

        <div class="layout-topbar-actions">
            <!-- Desktop Action Group -->
            <div class="desktop-action-group hidden lg:flex">
                <div class="action-pill">
                    <!-- Language Switcher -->
                    <div class="lang-switcher">
                        <button pButton label="FR" (click)="changeLang('fr')" [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('fr')" size="small" class="lang-btn"></button>
                        <button pButton label="AR" (click)="changeLang('ar')" [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('ar')" size="small" class="lang-btn font-arabic"></button>
                    </div>

                    <p-divider layout="vertical" styleClass="mx-1 !h-4 border-onas-border-card"></p-divider>

                    <button type="button" class="action-btn" (click)="toggleDarkMode()" [pTooltip]="'Mode Dark/Light'" tooltipPosition="bottom">
                        <i [ngClass]="{ 'pi ': true, 'pi-moon': layoutService.isDarkTheme(), 'pi-sun': !layoutService.isDarkTheme() }"></i>
                    </button>
                    
                 <!--    <div class="relative">
                        <button class="action-btn" pStyleClass="@next" enterFromClass="hidden" enterActiveClass="animate-scalein" leaveToClass="hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true" [pTooltip]="'Paramètres'" tooltipPosition="bottom">
                            <i class="pi pi-palette"></i>
                        </button>
                        <app-configurator />
                    </div> -->

                    <button type="button" class="action-btn relative" [routerLink]="['/notifications']" [pTooltip]="'Notifications'" tooltipPosition="bottom">
                        <i class="pi pi-bell"></i>
                    </button>
                </div>

                <div class="relative profile-wrapper">
                    <button type="button" class="desktop-profile-btn" (click)="layoutService.onTopbarMenuToggle()">
                        <div class="profile-info mr-3 text-end">
                            <span class="name">{{ authStore.user()?.name || 'Agent ONAS' }}</span>
                            <span class="role">{{ authStore.user()?.listRole?.[0]?.role || 'Administrateur' }}</span>
                        </div>
                        <div class="avatar-circle">
                            <i class="pi pi-user"></i>
                        </div>
                    </button>

                    <!-- Desktop Profile Dropdown -->
                    <div class="desktop-profile-menu" [ngClass]="{'active': layoutService.layoutState().topbarMenuActive}">
                        <div class="flex flex-col p-2">

                            <button type="button" class="dropdown-item" [routerLink]="['/parametres']" (click)="closeTopbarMenu()">
                                <i class="pi pi-cog"></i>
                                <span>{{ 'menu.parametres' | translate }}</span>
                            </button>
                            <p-divider styleClass="my-1 !opacity-50" />
                            <button type="button" class="dropdown-item logout-item" (click)="authStore.logout(); closeTopbarMenu()">
                                <i class="pi pi-sign-out"></i>
                                <span>{{ 'btn_deconecter' | translate }}</span>
                            </button>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Mobile Action Items -->
            <button class="layout-topbar-menu-button layout-topbar-action lg:hidden" (click)="layoutService.onTopbarMenuToggle()">
                <i class="pi pi-ellipsis-v"></i>
            </button>

            <!-- Mobile Overlay Menu -->
            <div class="layout-topbar-menu" [ngClass]="{'layout-topbar-menu-active': layoutService.layoutState().topbarMenuActive}">
                <div class="layout-topbar-menu-content">
                    <div class="profile-header-item mb-4">
                        <div class="avatar-container">
                            <i class="pi pi-user"></i>
                        </div>
                        <div class="user-details">
                            <span class="name">{{ authStore.user()?.name || 'Agent ONAS' }}</span>
                            <span class="role">{{ authStore.user()?.listRole?.[0]?.role || 'Administrateur' }}</span>
                        </div>
                    </div>

                    <div class="flex flex-col gap-1">
                        <div class="mobile-lang-group mb-2">
                            <button pButton label="FR" (click)="changeLang('fr')" [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('fr')" size="small" class="flex-1"></button>
                            <button pButton label="AR" (click)="changeLang('ar')" [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'" [text]="!languageService.isCurrent('ar')" size="small" class="flex-1 font-arabic"></button>
                        </div>

                        <button type="button" class="dropdown-item" (click)="toggleDarkMode()">
                            <i [ngClass]="{ 'pi ': true, 'pi-moon': layoutService.isDarkTheme(), 'pi-sun': !layoutService.isDarkTheme() }"></i>
                            <span>{{ layoutService.isDarkTheme() ? 'Mode Clair' : 'Mode Sombre' }}</span>
                        </button>
                        
                        <div class="relative">
                            <button type="button" class="dropdown-item" pStyleClass="@next" enterFromClass="hidden" enterActiveClass="animate-scalein" leaveToClass="hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true">
                                <i class="pi pi-palette"></i>
                                <span>Thème & Couleurs</span>
                            </button>
                            <app-configurator class="!static !w-full !p-3 !bg-onas-bg-soft !mt-2 !shadow-none !border-none !rounded-xl" />
                        </div>

                        <button type="button" class="dropdown-item" [routerLink]="['/notifications']" (click)="closeTopbarMenu()">
                            <i class="pi pi-bell"></i>
                            <span>{{ 'menu.notifications' | translate }}</span>
                        </button>

                        
                        <p-divider styleClass="my-2" />
                        
                        <button type="button" class="dropdown-item logout-item" (click)="authStore.logout(); closeTopbarMenu()">
                            <i class="pi pi-sign-out"></i>
                            <span>{{ 'btn_deconecter' | translate }}</span>
                        </button>
                    </div>
                </div>
            </div>
        </div>
    </div>`
})
export class AppTopbar implements OnDestroy {
    layoutService = inject(LayoutService);
    languageService = inject(LanguageService);
    protected authStore = inject(AuthStore);
    el = inject(ElementRef);
    private translate = inject(TranslateService);

    private outsideClickListener: ((event: MouseEvent) => void) | null = null;

    constructor() {
        this.bindOutsideClickListener();
    }

    toggleDarkMode() {
        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            darkTheme: !state.darkTheme
        }));
    }

    changeLang(lang: string) {
        this.languageService.setLanguage(lang);
    }

    closeTopbarMenu() {
        this.layoutService.layoutState.update((state) => ({
            ...state,
            topbarMenuActive: false
        }));
    }

    private bindOutsideClickListener() {
        if (!this.outsideClickListener) {
            this.outsideClickListener = (event: MouseEvent) => {
                if (this.isOutsideClicked(event)) {
                    this.layoutService.layoutState.update((prev) => ({ ...prev, topbarMenuActive: false }));
                }
            };
            document.addEventListener('click', this.outsideClickListener);
        }
    }

    private unbindOutsideClickListener() {
        if (this.outsideClickListener) {
            document.removeEventListener('click', this.outsideClickListener);
            this.outsideClickListener = null;
        }
    }

    private isOutsideClicked(event: MouseEvent): boolean {
        if (!this.layoutService.layoutState().topbarMenuActive) {
            return false;
        }

        const topbarButtonEl = document.querySelector('.layout-topbar-menu-button');
        const topbarMenuEl = document.querySelector('.layout-topbar-menu');
        const desktopMenuEl = document.querySelector('.desktop-profile-menu');
        const profileBtnEl = document.querySelector('.desktop-profile-btn');

        return !(
            topbarMenuEl?.isSameNode(event.target as Node) ||
            topbarMenuEl?.contains(event.target as Node) ||
            topbarButtonEl?.isSameNode(event.target as Node) ||
            topbarButtonEl?.contains(event.target as Node) ||
            desktopMenuEl?.isSameNode(event.target as Node) ||
            desktopMenuEl?.contains(event.target as Node) ||
            profileBtnEl?.isSameNode(event.target as Node) ||
            profileBtnEl?.contains(event.target as Node)
        );
    }

    ngOnDestroy() {
        this.unbindOutsideClickListener();
    }
}
