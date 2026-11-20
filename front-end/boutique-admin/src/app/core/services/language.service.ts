import { Injectable, inject, signal } from '@angular/core';
import { TranslateService } from '@ngx-translate/core';
import { PrimeNG } from 'primeng/config';
import { LayoutService } from '../layout/service/layout.service';

@Injectable({
    providedIn: 'root'
})
export class LanguageService {
    private translate = inject(TranslateService);
    private layoutService = inject(LayoutService);
    private primeng = inject(PrimeNG);

    private readonly STORAGE_KEY = 'bm_boutiqueadmin_lang';
    private readonly SUPPORTED_LANGS = ['fr', 'ar'];
    private readonly DEFAULT_LANG = 'fr';

    currentLang = signal<string>(this.DEFAULT_LANG);

    init() {
        let langToUse = this.DEFAULT_LANG;
        if (typeof window !== 'undefined') {
            const savedLang = localStorage.getItem(this.STORAGE_KEY);
            if (savedLang && this.SUPPORTED_LANGS.includes(savedLang)) {
                langToUse = savedLang;
            } else {
                const browserLang = this.translate.getBrowserLang();
                if (browserLang && this.SUPPORTED_LANGS.includes(browserLang)) {
                    langToUse = browserLang;
                }
            }
        }
        this.setLanguage(langToUse, false);
    }

    setLanguage(lang: string, save = true) {
        if (!this.SUPPORTED_LANGS.includes(lang)) {
            lang = this.DEFAULT_LANG;
        }

        this.currentLang.set(lang);
        this.translate.use(lang);

        this.translate.get('primeng').subscribe((res) => {
            if (res) {
                this.primeng.setTranslation(res);
            }
        });

        if (save && typeof window !== 'undefined') {
            localStorage.setItem(this.STORAGE_KEY, lang);
        }

        const isRtl = lang === 'ar';
        if (typeof document !== 'undefined') {
            document.documentElement.dir = isRtl ? 'rtl' : 'ltr';
            document.documentElement.lang = lang;
            if (document.body) {
                document.body.dir = isRtl ? 'rtl' : 'ltr';
            }
        }

        this.layoutService.layoutConfig.update((state) => ({
            ...state,
            rtl: isRtl
        }));
    }

    isCurrent(lang: string): boolean {
        return this.currentLang() === lang;
    }
}
