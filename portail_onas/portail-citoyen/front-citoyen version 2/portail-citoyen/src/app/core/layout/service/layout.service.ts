import { Injectable, effect, signal, computed } from '@angular/core';

export interface LayoutConfig {
    preset: string;
    primary: string;
    surface: string | undefined | null;
    darkTheme: boolean;
    menuMode: string;
    rtl: boolean;
}

interface LayoutState {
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
    layoutConfig = signal<LayoutConfig>(this.getInitialLayoutConfig());

    private getInitialLayoutConfig(): LayoutConfig {
        const defaultConfig: LayoutConfig = {
            preset: 'Aura',
            primary: 'sky',
            surface: null,
            darkTheme: false,
            menuMode: 'static',
            rtl: false
        };

        if (typeof window !== 'undefined') {
            const saved = localStorage.getItem('onas.theme');
            if (saved) {
                try {
                    const parsed = JSON.parse(saved);
                    return { ...defaultConfig, ...parsed };
                } catch (e) {
                    // Ignore parsing errors
                }
            }
        }
        return defaultConfig;
    }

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

    getPrimary = computed(() => this.layoutConfig().primary);

    getSurface = computed(() => this.layoutConfig().surface);

    isOverlay = computed(() => this.layoutConfig().menuMode === 'overlay');

    transitionComplete = signal<boolean>(false);

    private initialized = false;

    private _isDesktop = signal<boolean>(this.isDesktop());

    readonly isDesktopSignal = this._isDesktop.asReadonly();

    constructor() {
        if (typeof window !== 'undefined') {
            this._isDesktop.set(window.innerWidth > 991);
            window.addEventListener('resize', () => {
                this._isDesktop.set(window.innerWidth > 991);
            });
            // Apply initial dark theme state immediately on startup
            this.toggleDarkMode(this.layoutConfig());
        }
        effect(() => {
            const config = this.layoutConfig();

            if (!this.initialized || !config) {
                this.initialized = true;
                return;
            }

            // Persist theme/layout config to localStorage
            if (typeof window !== 'undefined') {
                localStorage.setItem('onas.theme', JSON.stringify(config));
            }

            this.handleDarkModeTransition(config);
        });
    }

    private handleDarkModeTransition(config: LayoutConfig): void {
        const supportsViewTransition = 'startViewTransition' in document;

        if (supportsViewTransition) {
            this.startViewTransition(config);
        } else {
            this.toggleDarkMode(config);
        }
    }

    private startViewTransition(config: LayoutConfig): void {
        document.startViewTransition(() => {
            this.toggleDarkMode(config);
        });
    }

    toggleDarkMode(config?: LayoutConfig): void {
        const _config = config || this.layoutConfig();
        if (_config.darkTheme) {
            document.documentElement.classList.add('app-dark');
        } else {
            document.documentElement.classList.remove('app-dark');
        }
    }

    onMenuToggle() {
        if (this.isOverlay()) {
            this.layoutState.update((prev) => ({ ...prev, overlayMenuActive: !this.layoutState().overlayMenuActive }));
        }

        if (this._isDesktop()) {
            this.layoutState.update((prev) => ({ ...prev, staticMenuDesktopInactive: !this.layoutState().staticMenuDesktopInactive }));
        } else {
            this.layoutState.update((prev) => ({ ...prev, mobileMenuActive: !this.layoutState().mobileMenuActive }));
        }

        // Reset topbar menu when main menu is toggled
        this.layoutState.update((prev) => ({ ...prev, topbarMenuActive: false }));
    }

    onTopbarMenuToggle() {
        this.layoutState.update((prev) => ({ ...prev, topbarMenuActive: !prev.topbarMenuActive }));
    }

    showConfigSidebar() {
        this.layoutState.update((prev) => ({ ...prev, configSidebarVisible: true }));
    }

    hideConfigSidebar() {
        this.layoutState.update((prev) => ({ ...prev, configSidebarVisible: false }));
    }

    isDesktop() {
        return typeof window !== 'undefined' ? window.innerWidth > 991 : true;
    }

    isMobile() {
        return !this.isDesktop();
    }
}
