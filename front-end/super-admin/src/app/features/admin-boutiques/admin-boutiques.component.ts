import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { PageHeaderComponent } from '../../shared/components/page-header.component';

@Component({
    selector: 'app-admin-boutiques',
    standalone: true,
    imports: [CommonModule, TranslateModule, ButtonModule, PageHeaderComponent],
    template: `
        <div>
            <app-page-header
                [title]="'admin_boutiques.title' | translate"
                [subtitle]="'admin_boutiques.subtitle' | translate"
            >
                <div actions>
                    <button pButton icon="pi pi-user-plus" [label]="'admin_boutiques.new_account' | translate" size="small"></button>
                </div>
            </app-page-header>

            <div class="card p-8 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 text-center shadow-xs">
                <i class="pi pi-users text-4xl text-slate-300 dark:text-zinc-600 mb-3"></i>
                <p class="text-slate-600 dark:text-slate-400 font-medium">{{ 'admin_boutiques.empty' | translate }}</p>
                <p class="text-xs text-slate-400 dark:text-zinc-500 mt-2">
                    Comptes commerçants ADMIN_BOUTIQUE créés exclusivement par le Super Admin (aucun CRUD de boutiques distinct).
                </p>
            </div>
        </div>
    `
})
export class AdminBoutiquesComponent {}
