import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
    selector: 'app-payments',
    standalone: true,
    imports: [CommonModule, TranslateModule, ButtonModule, PageHeaderComponent],
    template: `
        <div>
            <app-page-header
                [title]="'payments.title' | translate"
                [subtitle]="'payments.subtitle' | translate"
            >
                <div actions>
                    <button pButton icon="pi pi-plus" [label]="'payments.new_payment' | translate" size="small" severity="success"></button>
                </div>
            </app-page-header>

            <div class="card p-8 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 text-center shadow-xs">
                <i class="pi pi-money-bill text-4xl text-slate-300 dark:text-zinc-600 mb-3"></i>
                <p class="text-slate-600 dark:text-slate-400 font-medium">{{ 'payments.empty' | translate }}</p>
                <p class="text-xs text-slate-400 dark:text-zinc-500 mt-2">
                    Règlements fournisseurs enregistrés en espèces uniquement. Montants en dinar tunisien (TND) avec 3 décimales.
                </p>
            </div>
        </div>
    `
})
export class PaymentsComponent {}
