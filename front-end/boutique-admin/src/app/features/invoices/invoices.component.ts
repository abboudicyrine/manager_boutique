import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
    selector: 'app-invoices',
    standalone: true,
    imports: [CommonModule, TranslateModule, ButtonModule, PageHeaderComponent],
    template: `
        <div>
            <app-page-header
                [title]="'invoices.title' | translate"
                [subtitle]="'invoices.subtitle' | translate"
            >
                <div actions>
                    <button pButton icon="pi pi-plus" [label]="'invoices.new_invoice' | translate" size="small" severity="success"></button>
                </div>
            </app-page-header>

            <div class="card p-8 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 text-center shadow-xs">
                <i class="pi pi-file-check text-4xl text-slate-300 dark:text-zinc-600 mb-3"></i>
                <p class="text-slate-600 dark:text-slate-400 font-medium">{{ 'invoices.empty' | translate }}</p>
                <p class="text-xs text-slate-400 dark:text-zinc-500 mt-2">
                    Prise en charge multi-photos par facture et suggestion des montants par OCR avec confirmation utilisateur.
                </p>
            </div>
        </div>
    `
})
export class InvoicesComponent {}
