import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
    selector: 'app-settings',
    standalone: true,
    imports: [CommonModule, TranslateModule, PageHeaderComponent],
    template: `
        <div>
            <app-page-header
                [title]="'settings.title' | translate"
                [subtitle]="'settings.subtitle' | translate"
            >
            </app-page-header>

            <div class="card p-6 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                <h3 class="text-base font-semibold text-slate-800 dark:text-white mb-2">Paramètres de la Plateforme</h3>
                <p class="text-sm text-slate-500 dark:text-slate-400">
                    Configuration générale du système de gestion des boutiques (activation manuelle des abonnements, politique de rétention, formats acceptés).
                </p>
            </div>
        </div>
    `
})
export class SettingsComponent {}
