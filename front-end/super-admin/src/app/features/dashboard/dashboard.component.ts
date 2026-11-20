import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { CardModule } from 'primeng/card';
import { ButtonModule } from 'primeng/button';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { StatusBadgeComponent } from '../../shared/components/status-badge.component';

@Component({
    selector: 'app-dashboard',
    standalone: true,
    imports: [CommonModule, TranslateModule, CardModule, ButtonModule, PageHeaderComponent, StatusBadgeComponent],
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
                                {{ 'dashboard.total_admin_boutiques' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-slate-800 dark:text-white mt-1">0</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-blue-50 dark:bg-blue-950/40 text-blue-600 flex items-center justify-center">
                            <i class="pi pi-users text-lg"></i>
                        </div>
                    </div>
                </div>

                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.active_subscriptions' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-emerald-600 dark:text-emerald-400 mt-1">0</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-emerald-50 dark:bg-emerald-950/40 text-emerald-600 flex items-center justify-center">
                            <i class="pi pi-check-circle text-lg"></i>
                        </div>
                    </div>
                </div>

                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.expiring_soon' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-amber-600 dark:text-amber-400 mt-1">0</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-amber-50 dark:bg-amber-950/40 text-amber-600 flex items-center justify-center">
                            <i class="pi pi-clock text-lg"></i>
                        </div>
                    </div>
                </div>

                <div class="card p-4 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                    <div class="flex items-center justify-between">
                        <div>
                            <span class="text-xs font-medium text-slate-500 dark:text-slate-400 uppercase tracking-wider">
                                {{ 'dashboard.monthly_growth' | translate }}
                            </span>
                            <div class="text-2xl font-bold text-indigo-600 dark:text-indigo-400 mt-1">+0%</div>
                        </div>
                        <div class="w-10 h-10 rounded-lg bg-indigo-50 dark:bg-indigo-950/40 text-indigo-600 flex items-center justify-center">
                            <i class="pi pi-chart-line text-lg"></i>
                        </div>
                    </div>
                </div>
            </div>

            <!-- Initial Shell Status Section -->
            <div class="card p-6 rounded-xl border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 shadow-xs">
                <div class="flex items-center justify-between mb-4">
                    <h2 class="text-lg font-bold text-slate-800 dark:text-white">Plateforme Initialisée</h2>
                    <app-status-badge value="STANDALONE READY" type="success"></app-status-badge>
                </div>
                <p class="text-sm text-slate-600 dark:text-slate-400 leading-relaxed">
                    Le module Super Admin est configuré avec Angular 21, Sakai, PrimeNG 21 et Tailwind CSS v4.
                    La gestion des comptes ADMIN_BOUTIQUE et des abonnements est prête pour l'intégration API.
                </p>
            </div>
        </div>
    `
})
export class DashboardComponent {}
