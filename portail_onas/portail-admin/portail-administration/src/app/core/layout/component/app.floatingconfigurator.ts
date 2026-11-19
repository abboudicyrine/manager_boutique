import { Component, computed, inject, input, OnInit } from '@angular/core';
import { ButtonModule } from 'primeng/button';
import { StyleClassModule } from 'primeng/styleclass';
import { AppConfigurator } from './app.configurator';
import { LayoutService } from '@/app/core/layout/service/layout.service';
import { CommonModule } from '@angular/common';
import { SelectButtonModule } from 'primeng/selectbutton';
import { FormsModule } from '@angular/forms';
import { LanguageService } from '../../services/language.service';

@Component({
    selector: 'app-floating-configurator',
    standalone: true,
    imports: [CommonModule, ButtonModule, StyleClassModule, AppConfigurator, SelectButtonModule, FormsModule],
    template: `
        <div class="flex items-center gap-4 top-8 right-8 z-[1000]" [ngClass]="{'fixed':float()}">
            <!-- Language Switcher -->
            <p-selectbutton 
                [options]="languageOptions" 
                [ngModel]="languageService.currentLang()" 
                (onChange)="onLanguageChange($event)"
                optionLabel="label" 
                optionValue="value"
                styleClass="shadow-sm">
            </p-selectbutton>

            <!-- Dark Mode Toggle -->
            <p-button type="button" (onClick)="toggleDarkMode()" [rounded]="true" [icon]="isDarkTheme() ? 'pi pi-moon' : 'pi pi-sun'" severity="secondary" />
            
            <!-- Theme Configurator -->
            <div class="relative">
<!--                 <p-button icon="pi pi-palette" pStyleClass="@next" enterFromClass="hidden" enterActiveClass="animate-scalein" leaveToClass="hidden" leaveActiveClass="animate-fadeout" [hideOnOutsideClick]="true" type="button" rounded />
 -->                <app-configurator />
            </div>
        </div>
    `
})
export class AppFloatingConfigurator {
    private layoutService = inject(LayoutService);
    public languageService = inject(LanguageService);

    float = input<boolean>(true);

    languageOptions = [
        { label: 'FR', value: 'fr' },
        { label: 'AR', value: 'ar' }
    ];

    isDarkTheme = computed(() => this.layoutService.layoutConfig().darkTheme);

    onLanguageChange(event: any) {
        const lang = event.value;
        if (lang) {
            this.languageService.setLanguage(lang);
        }
    }

    toggleDarkMode() {
        this.layoutService.layoutConfig.update((state) => ({ ...state, darkTheme: !state.darkTheme }));
    }
}
