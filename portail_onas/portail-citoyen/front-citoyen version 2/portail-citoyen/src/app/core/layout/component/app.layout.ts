import { Component, computed, effect, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { AppTopbar } from './app.topbar';
import { AppSidebar } from './app.sidebar';
import { AppFooter } from './app.footer';
import { LayoutService } from '@/app/core/layout/service/layout.service';
import { LoaderStore } from '../../ui/loader.store';
import { LoaderOverlay } from './loader-overlay';
import { TopProgressBar } from './top-progress-bar';
import { TranslateModule } from '@ngx-translate/core';

@Component({
    selector: 'app-layout',
    standalone: true,
    imports: [CommonModule, AppTopbar, AppSidebar, RouterModule, AppFooter, LoaderOverlay, TopProgressBar, TranslateModule],
    template: `
    <app-top-progress-bar />

    @if (loader.overlayVisible()) {
    <app-loader-overlay
        [label]="'common.loading' | translate"
        ariaLabel="Please wait, data is loading"
        size="56px">
    </app-loader-overlay>
    }

    <div class="layout-wrapper" [ngClass]="containerClass()">
        <div class="app-shell-background-layer"></div>
        <app-topbar></app-topbar>
        <app-sidebar></app-sidebar>
        <div class="layout-main-container">
            <div class="layout-main">
                <router-outlet></router-outlet>
                <app-footer></app-footer>
            </div>
        </div>
        <div class="layout-mask"></div>
    </div> `
})
export class AppLayout {
    layoutService = inject(LayoutService);
    loader = inject(LoaderStore);


    constructor() {
        effect(() => {
            const state = this.layoutService.layoutState();
            if (state.mobileMenuActive) {
                document.body.classList.add('blocked-scroll');
            } else {
                document.body.classList.remove('blocked-scroll');
            }
        });
    }

    containerClass = computed(() => {
        const config = this.layoutService.layoutConfig();
        const state = this.layoutService.layoutState();
        return {
            'layout-overlay': config.menuMode === 'overlay',
            'layout-static': config.menuMode === 'static',
            'layout-static-inactive': state.staticMenuDesktopInactive && config.menuMode === 'static',
            'layout-overlay-active': state.overlayMenuActive,
            'layout-mobile-active': state.mobileMenuActive,
            'layout-rtl': config.rtl
        };
    })
}
