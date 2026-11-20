import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
    selector: 'app-dashboard',
    standalone: true,
    imports: [CommonModule, TranslateModule, ButtonModule, PageHeaderComponent, StatusBadgeComponent],
    template: `
        <div>
            <app-page-header
                [title]="'dashboard.title' | translate"
                [subtitle]="'dashboard.subtitle' | translate"
            >
            </app-page-header>

            <!-- Responsive Metric Cards Grid -->
            <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 mb-6">
                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.total_suppliers' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-slate-800 dark:text-white mt-1">0</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-emerald-50 dark:bg-emerald-950/40 text-emerald-600 flex items-center justify-center">
                            <i class="pi pi-truck text-lg"></i>
                        </div>
                    </div>
                </div>

                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.unpaid_invoices' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-amber-600 dark:text-amber-400 mt-1">0</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-amber-50 dark:bg-amber-950/40 text-amber-600 flex items-center justify-center">
                            <i class="pi pi-file-excel text-lg"></i>
                        </div>
                    </div>
                </div>

                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.total_due' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-rose-600 dark:text-rose-400 mt-1">0.000 TND</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-rose-50 dark:bg-rose-950/40 text-rose-600 flex items-center justify-center">
                            <i class="pi pi-dollar text-lg"></i>
                        </div>
                    </div>
                </div>

                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.cash_paid_month' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-teal-600 dark:text-teal-400 mt-1">0.000 TND</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-teal-50 dark:bg-teal-950/40 text-teal-600 flex items-center justify-center">
                            <i class="pi pi-wallet text-lg"></i>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Initial Shell Status Section -->
            <div class="card p-6 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                <div class="flex items-center justify-between mb-4">
                    <h2 class="text-lg font-bold text-slate-800 dark:text-white">Espace Boutique Prêt</h2>
                    <app-status-badge value="BOUTIQUE STANDALONE" type="success"></app-status-badge>
                </div>
                <p class="text-sm text-slate-600 dark:text-slate-400 leading-relaxed">
                    Module d'administration boutique initialisé avec Angular 21, Sakai, PrimeNG 21 et Tailwind CSS v4.
                    La gestion des fournisseurs, des factures multi-photos et des règlements en espèces (TND 3 décimales) est prête.
                </p>
            </div>
        </div>
    `
})
export class DashboardComponent {}
