import { Injectable, computed, effect, signal } from '@angular/core';

export interface LayoutConfig {
    preset: string;
    primary: string;
    surface: string | undefined | null;
    darkTheme: boolean;
    menuMode: string;
    rtl: boolean;
}

export interface LayoutState {
    staticMenuDesktopInactive: boolean;
    overlayMenuActive: boolean;
    configSidebarVisible: boolean;
    mobileMenuActive: boolean;
    menuHoverActive: boolean;
    activePath: string | null;
    topbarMenuActive: boolean;
}

@Injectable({
    providedIn: 'root'
})
export class LayoutService {
    layoutConfig = signal<LayoutConfig>({
        preset: 'Aura',
        primary: 'emerald',
        surface: null,
        darkTheme: false,
        menuMode: 'static',
        rtl: false
    });

    layoutState = signal<LayoutState>({
        staticMenuDesktopInactive: false,
        overlayMenuActive: false,
        configSidebarVisible: false,
        mobileMenuActive: false,
        menuHoverActive: false,
        activePath: null,
        topbarMenuActive: false
    });

    theme = computed(() => (this.layoutConfig().darkTheme ? 'light' : 'dark'));
    isSidebarActive = computed(() => this.layoutState().overlayMenuActive || this.layoutState().mobileMenuActive);
    isDarkTheme = computed(() => this.layoutConfig().darkTheme);

    constructor() {
        if (typeof window !== 'undefined') {
            const saved = localStorage.getItem('bm.boutiqueadmin.theme');
            if (saved) {
                try {
                    const parsed = JSON.parse(saved);
                    this.layoutConfig.set(parsed);
                } catch {}
            }
            this.applyDarkTheme(this.layoutConfig().darkTheme);
        }

        effect(() => {
            const config = this.layoutConfig();
            if (typeof window !== 'undefined') {
                localStorage.setItem('bm.boutiqueadmin.theme', JSON.stringify(config));
                this.applyDarkTheme(config.darkTheme);
            }
        });
    }

    private applyDarkTheme(dark: boolean) {
        if (typeof document !== 'undefined') {
            if (dark) {
                document.documentElement.classList.add('app-dark');
            } else {
                document.documentElement.classList.remove('app-dark');
            }
        }
    }

    onMenuToggle() {
        if (this.isOverlay()) {
            this.layoutState.update((prev) => ({ ...prev, overlayMenuActive: !prev.overlayMenuActive }));
        }
        if (this.isDesktop()) {
            this.layoutState.update((prev) => ({ ...prev, staticMenuDesktopInactive: !prev.staticMenuDesktopInactive }));
        } else {
            this.layoutState.update((prev) => ({ ...prev, mobileMenuActive: !prev.mobileMenuActive }));
        }
    }

    onTopbarMenuToggle() {
        this.layoutState.update((prev) => ({ ...prev, topbarMenuActive: !prev.topbarMenuActive }));
    }

    toggleDarkMode() {
        this.layoutConfig.update((prev) => ({ ...prev, darkTheme: !prev.darkTheme }));
    }

    isOverlay() {
        return this.layoutConfig().menuMode === 'overlay';
    }

    isDesktop() {
        return typeof window !== 'undefined' ? window.innerWidth > 991 : true;
    }
}
