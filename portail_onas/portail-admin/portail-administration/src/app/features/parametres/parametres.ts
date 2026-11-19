import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { DividerModule } from 'primeng/divider';
import { InputTextModule } from 'primeng/inputtext';
import { ToggleButtonModule } from 'primeng/togglebutton';
import { FormsModule } from '@angular/forms';
import { LayoutService } from '../../core/layout/service/layout.service';
import { LanguageService } from '../../core/services/language.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
  selector: 'app-admin-settings',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    CardModule,
    ButtonModule,
    DividerModule,
    InputTextModule,
    ToggleButtonModule,
    FormsModule,
    PageHeaderComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'settings.title' | translate" 
        [subtitle]="'Configuration de l\\'application, préférences d\\'affichage et de traduction'" />

      <div class="grid grid-cols-12 gap-6">
        <!-- Appearance Section -->
        <div class="col-span-12 md:col-span-6">
          <p-card [header]="'settings.appearance.title' | translate" styleClass="h-full shadow-sm border border-onas-border-card bg-onas-bg-card rounded-2xl">
            <div class="flex flex-col gap-4 mt-1">
              <p class="text-xs text-onas-text-body font-semibold">{{ 'settings.appearance.subtitle' | translate }}</p>
              
              <div class="flex items-center justify-between p-3.5 bg-onas-bg-soft rounded-2xl border border-onas-border-card">
                <span class="text-xs font-bold text-onas-text-title">
                  {{ 'settings.appearance.theme' | translate }}: 
                  <span class="text-blue-600 dark:text-sky-400 font-black ml-1 uppercase">
                    {{ (layoutService.isDarkTheme() ? 'settings.appearance.dark' : 'settings.appearance.light') | translate }}
                  </span>
                </span>
                <p-button 
                  [label]="'settings.appearance.toggle_theme' | translate" 
                  [icon]="layoutService.isDarkTheme() ? 'pi pi-sun' : 'pi pi-moon'" 
                  [severity]="layoutService.isDarkTheme() ? 'secondary' : 'primary'"
                  styleClass="rounded-xl font-bold px-4 py-2 text-xs"
                  (click)="toggleDarkMode()">
                </p-button>
              </div>
            </div>
          </p-card>
        </div>

        <!-- Language Section -->
        <div class="col-span-12 md:col-span-6">
          <p-card [header]="'settings.language.title' | translate" styleClass="h-full shadow-sm border border-onas-border-card bg-onas-bg-card rounded-2xl">
            <div class="flex flex-col gap-4 mt-1">
              <p class="text-xs text-onas-text-body font-semibold">{{ 'settings.language.subtitle' | translate }}</p>
              
              <div class="flex gap-3">
                <p-button 
                  label="Français" 
                  [severity]="languageService.isCurrent('fr') ? 'primary' : 'secondary'"
                  [text]="!languageService.isCurrent('fr')"
                  styleClass="flex-1 text-center justify-center rounded-xl font-bold py-2 text-xs"
                  (click)="changeLang('fr')">
                </p-button>
                <p-button 
                  label="العربية" 
                  [severity]="languageService.isCurrent('ar') ? 'primary' : 'secondary'"
                  [text]="!languageService.isCurrent('ar')"
                  styleClass="flex-1 font-arabic text-center justify-center rounded-xl font-bold py-2 text-xs"
                  (click)="changeLang('ar')">
                </p-button>
              </div>
            </div>
          </p-card>
        </div>

        <!-- Administration general config -->
        <div class="col-span-12">
          <p-card header="Configurations Back Office (SIC / API)" styleClass="shadow-sm border border-onas-border-card bg-onas-bg-card rounded-2xl">
            <div class="flex flex-col gap-5 mt-1">
              <p class="text-xs text-onas-text-body font-semibold">Ajustez les paramètres d'intégration technique et de validation automatique des dossiers.</p>
              
              <div class="grid grid-cols-12 gap-5">
                <div class="col-span-12 md:col-span-6 flex flex-col gap-2">
                  <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ml-1">Adresse API Centrale SIC</label>
                  <input pInputText type="text" class="w-full rounded-xl border border-onas-border-card py-3 text-xs font-semibold px-4 outline-none focus:border-onas-ui-text-accent" value="https://sic.onas.nat.tn/api/v1" />
                </div>

                <div class="col-span-12 md:col-span-6 flex flex-col gap-2">
                  <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ml-1">Délai d'expiration Session Agent (minutes)</label>
                  <input pInputText type="number" class="w-full rounded-xl border border-onas-border-card py-3 text-xs font-semibold px-4 outline-none focus:border-onas-ui-text-accent" value="30" />
                </div>

                <div class="col-span-12 md:col-span-6 flex items-center justify-between p-4 bg-onas-bg-soft rounded-2xl border border-onas-border-card">
                  <div class="flex flex-col">
                    <span class="text-xs font-black text-onas-text-title">Vérification Automatique CIN via SIC</span>
                    <span class="text-[11px] text-onas-text-muted font-medium">Interroger le registre civil lors de la création du compte</span>
                  </div>
                  <p-toggleButton onLabel="Actif" offLabel="Inactif" [ngModel]="true" styleClass="rounded-xl text-xs"></p-toggleButton>
                </div>

                <div class="col-span-12 md:col-span-6 flex items-center justify-between p-4 bg-onas-bg-soft rounded-2xl border border-onas-border-card">
                  <div class="flex flex-col">
                    <span class="text-xs font-black text-onas-text-title">Notification SMS aux Citoyens</span>
                    <span class="text-[11px] text-onas-text-muted font-medium">Envoyer des SMS automatiques à chaque étape d'instruction</span>
                  </div>
                  <p-toggleButton onLabel="Actif" offLabel="Inactif" [ngModel]="true" styleClass="rounded-xl text-xs"></p-toggleButton>
                </div>
              </div>

              <div class="flex justify-end gap-3 mt-4 pt-4 border-t border-onas-border-subtle/50">
                <p-button label="Enregistrer les modifications" severity="primary" styleClass="rounded-xl px-6 py-2.5 text-xs font-bold transition-all duration-200 shadow-sm hover:shadow-md"></p-button>
              </div>
            </div>
          </p-card>
        </div>
      </div>
    </div>
  `
})
export class Parametres {
  layoutService = inject(LayoutService);
  languageService = inject(LanguageService);

  toggleDarkMode() {
    this.layoutService.layoutConfig.update((state) => ({
      ...state,
      darkTheme: !state.darkTheme
    }));
  }

  changeLang(lang: string) {
    this.languageService.setLanguage(lang);
  }
}
