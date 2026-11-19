import { Injectable, signal, computed, effect, inject } from '@angular/core';
import { LanguageService } from './language.service';

export interface LayoutConfig {
    darkTheme: boolean;
    primary: string;
    surface: string | null;
    preset: string;
    menuMode: string;
}

@Injectable({
    providedIn: 'root'
})
export class LayoutService {
    private languageService = inject(LanguageService);

    layoutConfig = signal<LayoutConfig>({
        darkTheme: false,
        primary: 'sky',
        surface: null,
        preset: 'Aura',
        menuMode: 'static'
    });

    isRTL = this.languageService.isRTL;
    isDarkTheme = computed(() => this.layoutConfig().darkTheme);

    constructor() {
        effect(() => {
            const config = this.layoutConfig();
            if (config.darkTheme) {
                document.documentElement.classList.add('app-dark');
            } else {
                document.documentElement.classList.remove('app-dark');
            }
        });
    }

    toggleDarkMode() {
        this.layoutConfig.update((config) => ({ ...config, darkTheme: !config.darkTheme }));
    }
}
