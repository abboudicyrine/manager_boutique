import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
    selector: 'app-settings',
    standalone: true,
    imports: [CommonModule, TranslateModule, PageHeaderComponent, StatusBadgeComponent],
    template: `
        <div>
            <app-page-header
                [title]="'settings.title' | translate"
                [subtitle]="'settings.subtitle' | translate"
            >
            </app-page-header>

            <div class="card p-6 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs mb-4">
                <div class="flex items-center justify-between mb-4">
                    <h3 class="text-base font-semibold text-slate-800 dark:text-white">Statut de l'Abonnement</h3>
                    <app-status-badge value="ACTIF" type="success"></app-status-badge>
                </div>
                <p class="text-sm text-slate-500 dark:text-slate-400">
                    Abonnement unique activé manuellement par le Super Administrateur. Données isolées pour cette boutique.
                </p>
            </div>
        </div>
    `
})
export class SettingsComponent {}
