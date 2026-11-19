import { Injectable, signal, effect, inject, computed, untracked } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { STORAGE_KEYS } from '../constants/storage.constants';

export type Language = 'fr' | 'ar';

@Injectable({
    providedIn: 'root'
})
export class LanguageService {
    private translate = inject(TranslateService);

    currentLang = signal<Language>(this.getInitialLanguage());
    readonly isRTL = computed(() => this.currentLang() === 'ar');

    constructor() {
        // Effect to handle language changes reactively
        effect(() => {
            const lang = this.currentLang();
            // Use untracked to prevent any potential reactive loops from side effects
            untracked(() => {
                this.applyLanguage(lang);
            });
        });
    }

    /**
     * Initialize service settings. Called via APP_INITIALIZER.
     */
    init() {
        this.applyLanguage(this.currentLang());
    }

    private getInitialLanguage(): Language {
        const storedLang = localStorage.getItem(STORAGE_KEYS.LANGUAGE) as Language;
        if (storedLang && (storedLang === 'fr' || storedLang === 'ar')) {
            return storedLang;
        }

        const browserLang = this.translate.getBrowserLang();
        if (browserLang && (browserLang === 'fr' || browserLang === 'ar')) {
            return browserLang as Language;
        }

        return 'fr';
    }

    setLanguage(lang: Language) {
        // Guard: do not update if same language to prevent unnecessary cycles
        if (this.currentLang() === lang) return;
        this.currentLang.set(lang);
    }

    private applyLanguage(lang: Language) {
        // 1. Update ngx-translate
        this.translate.use(lang);

        // 2. Update localStorage
        localStorage.setItem(STORAGE_KEYS.LANGUAGE, lang);

        // 3. Update DOM attributes
        const dir = lang === 'ar' ? 'rtl' : 'ltr';
        document.documentElement.lang = lang;
        document.documentElement.dir = dir;
    }

    toggleLanguage() {
        this.setLanguage(this.currentLang() === 'fr' ? 'ar' : 'fr');
    }
}
