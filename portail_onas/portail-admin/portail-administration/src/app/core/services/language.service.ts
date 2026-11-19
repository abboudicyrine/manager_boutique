import { Injectable, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { PrimeNG } from 'primeng/config';
import { LayoutService } from '../layout/service/layout.service';
import { STORAGE_KEYS } from '../constants/storage.constants';

@Injectable({
    providedIn: 'root'
})
export class LanguageService {
    private translate = inject(TranslateService);
    private layoutService = inject(LayoutService);
    private primeng = inject(PrimeNG);

    private readonly STORAGE_KEY = STORAGE_KEYS.LANGUAGE;
    private readonly SUPPORTED_LANGS = ['fr', 'ar'];
    private readonly DEFAULT_LANG = 'fr';

    currentLang = signal<string>(this.DEFAULT_LANG);

    constructor() {}

    /**
     * Initializes the language from localStorage or browser preferences.
     * Should be called at application startup (e.g., in AppComponent).
     */
    init() {
        const savedLang = localStorage.getItem(this.STORAGE_KEY);
        let langToUse = this.DEFAULT_LANG;

        if (savedLang && this.SUPPORTED_LANGS.includes(savedLang)) {
            langToUse = savedLang;
        } else {
            const browserLang = this.translate.getBrowserLang();
            if (browserLang && this.SUPPORTED_LANGS.includes(browserLang)) {
                langToUse = browserLang;
            }
        }

        this.setLanguage(langToUse, false);
    }

    /**
     * Updates the application language, direction, and persists the choice.
     * @param lang The language code ('fr' or 'ar')
     * @param save Whether to persist to localStorage (default: true)
     */
    setLanguage(lang: string, save = true) {
        if (!this.SUPPORTED_LANGS.includes(lang)) {
            lang = this.DEFAULT_LANG;
        }

        this.currentLang.set(lang);
        this.translate.use(lang);

        this.translate.get('primeng').subscribe((res) => {
            this.primeng.setTranslation(res);
        });
        
        if (save) {
            localStorage.setItem(this.STORAGE_KEY, lang);
        }

        const isRtl = lang === 'ar';
        document.documentElement.dir = isRtl ? 'rtl' : 'ltr';
        document.documentElement.lang = lang;
        if (typeof document !== 'undefined' && document.body) {
            document.body.dir = isRtl ? 'rtl' : 'ltr';
        }

        // Synchronize with LayoutService for RTL support in the UI
        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            rtl: isRtl
        }));
    }

    /**
     * Checks if a language is currently active.
     */
    isCurrent(lang: string): boolean {
        return this.currentLang() === lang;
    }
}
