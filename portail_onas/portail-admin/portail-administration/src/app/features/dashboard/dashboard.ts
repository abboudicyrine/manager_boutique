import { Component, OnInit, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { DashboardService } from '../../core/services/dashboard.service';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { Router } from '@angular/router';
import { getBranchementStatusLabelKey, getBranchementStatusSeverity } from '../../core/constants/branchement.constants';

@Component({
  selector: 'app-admin-dashboard',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    ButtonModule,
    PageHeaderComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'menu.dashboard' | translate" 
        [subtitle]="'dashboard.subtitle' | translate" />

      <!-- Loading State (Skeleton) -->
      @if (loading()) {
        <div class="grid grid-cols-12 gap-4 lg:gap-6 animate-pulse">
          @for (i of [1, 2, 3, 4]; track i) {
            <div class="col-span-12 md:col-span-6 lg:col-span-3">
              <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-5 h-32"></div>
            </div>
          }
        </div>
      } @else if (error()) {
        <!-- Error State -->
        <div class="flex flex-col items-center justify-center p-12 bg-onas-bg-card border border-onas-border-card rounded-2xl text-center animate-fadein">
          <i class="pi pi-exclamation-triangle text-4xl text-red-500 mb-4 animate-bounce"></i>
          <h2 class="text-lg font-bold text-onas-text-title mb-2">{{ 'dashboard.error_loading' | translate }}</h2>
          <p-button 
            [label]="'dashboard.retry' | translate" 
            icon="pi pi-refresh" 
            severity="primary" 
            (onClick)="loadDashboardData()"
            styleClass="rounded-xl font-bold text-xs px-6 py-2.5 mt-4">
          </p-button>
        </div>
      } @else if (statistics()) {
        <!-- Metric Cards Row -->
        <div class="grid grid-cols-12 gap-4 lg:gap-6 animate-fadein">
          <!-- Citizens Card -->
          <div class="col-span-12 md:col-span-6 lg:col-span-3">
            <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex items-center justify-between transition-all hover:shadow-md hover:border-onas-ui-text-accent/20">
              <div class="flex flex-col gap-1.5 flex-1">
                <span class="text-[9px] font-bold text-onas-text-muted uppercase tracking-wider">{{ 'dashboard.citizens' | translate }}</span>
                <span class="text-3xl font-black text-onas-text-title truncate">{{ statistics()?.totalCitizens | number }}</span>
                <span class="text-[10px] text-green-500 font-semibold flex items-center gap-1">
                  <i class="pi pi-check-circle text-[9px]"></i> {{ 'dashboard.active' | translate }}
                </span>
              </div>
              <div class="w-12 h-12 rounded-xl bg-sky-50 dark:bg-sky-950/30 flex items-center justify-center shadow-sm flex-shrink-0">
                <i class="pi pi-users text-sky-500 text-lg"></i>
              </div>
            </div>
          </div>

          <!-- Connection Requests Card -->
          <div class="col-span-12 md:col-span-6 lg:col-span-3">
            <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex items-center justify-between transition-all hover:shadow-md hover:border-onas-ui-text-accent/20">
              <div class="flex flex-col gap-1.5 flex-1">
                <span class="text-[9px] font-bold text-onas-text-muted uppercase tracking-wider">{{ 'dashboard.requests' | translate }}</span>
                <span class="text-3xl font-black text-onas-text-title truncate">{{ statistics()?.totalSubmittedBranchementRequests | number }}</span>
                <span class="text-[10px] text-green-500 font-semibold flex flex-wrap items-center gap-1">
                  <i class="pi pi-check text-[9px]"></i> {{ 'dashboard.total_submitted' | translate }}
                  @if (statistics()?.totalPendingRequests !== null && statistics()?.totalPendingRequests !== undefined) {
                    <span class="mx-1 text-onas-text-muted opacity-60">•</span>
                    <span class="text-amber-500 flex items-center gap-1">
                      <i class="pi pi-clock text-[9px]"></i>
                      {{ statistics()?.totalPendingRequests }} {{ 'dashboard.pending' | translate }}
                    </span>
                  }
                </span>
              </div>
              <div class="w-12 h-12 rounded-xl bg-amber-50 dark:bg-amber-950/30 flex items-center justify-center shadow-sm flex-shrink-0">
                <i class="pi pi-file-edit text-amber-500 text-lg"></i>
              </div>
            </div>
          </div>

          <!-- Attached Documents Card -->
          <div class="col-span-12 md:col-span-6 lg:col-span-3">
            <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex items-center justify-between transition-all hover:shadow-md hover:border-onas-ui-text-accent/20">
              <div class="flex flex-col gap-1.5 flex-1">
                <span class="text-[9px] font-bold text-onas-text-muted uppercase tracking-wider">{{ 'dashboard.attachments' | translate }}</span>
                <span class="text-3xl font-black text-onas-text-title truncate">
                  @if (statistics()?.totalUploadedDocuments !== null && statistics()?.totalUploadedDocuments !== undefined) {
                    {{ statistics()?.totalUploadedDocuments | number }}
                  } @else {
                    <span class="text-sm font-bold text-red-500">{{ 'dashboard.data_unavailable' | translate }}</span>
                  }
                </span>
                <span class="text-[10px] text-green-500 font-semibold flex items-center gap-1">
                  <i class="pi pi-file text-[9px]"></i> {{ 'dashboard.documents_provided' | translate }}
                </span>
              </div>
              <div class="w-12 h-12 rounded-xl bg-purple-50 dark:bg-purple-950/30 flex items-center justify-center shadow-sm flex-shrink-0">
                <i class="pi pi-paperclip text-purple-500 text-lg"></i>
              </div>
            </div>
          </div>

          <!-- Payments Card -->
          <div class="col-span-12 md:col-span-6 lg:col-span-3">
            <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex items-center justify-between transition-all hover:shadow-md hover:border-onas-ui-text-accent/20">
              <div class="flex flex-col gap-1.5 flex-1">
                <span class="text-[9px] font-bold text-onas-text-muted uppercase tracking-wider">{{ 'dashboard.payments' | translate }}</span>
                <span class="text-2xl font-black text-onas-text-title truncate">
                  @if (statistics()?.totalPaymentsAmount !== null && statistics()?.totalPaymentsAmount !== undefined) {
                    {{ statistics()?.totalPaymentsAmount | number:'1.3-3' }} <span class="text-xs font-bold text-onas-text-muted">TND</span>
                  } @else {
                    <span class="text-sm font-bold text-red-500">{{ 'dashboard.data_unavailable' | translate }}</span>
                  }
                </span>
                <span class="text-[10px] text-green-500 font-semibold flex items-center gap-1">
                  <i class="pi pi-wallet text-[9px]"></i> {{ 'dashboard.total_collected' | translate }}
                </span>
              </div>
              <div class="w-12 h-12 rounded-xl bg-emerald-50 dark:bg-emerald-950/30 flex items-center justify-center shadow-sm flex-shrink-0">
                <i class="pi pi-credit-card text-emerald-500 text-lg"></i>
              </div>
            </div>
          </div>
        </div>

        <!-- Recent Requests Section -->
        <div class="flex flex-col gap-4 mt-6 animate-fadein">
          <div class="flex items-center justify-between">
            <h2 class="text-base font-bold text-onas-text-title flex items-center gap-2">
              <i class="pi pi-history text-onas-ui-text-accent"></i>
              {{ 'dashboard.recent_requests' | translate }}
            </h2>
            <button 
              (click)="viewAllRequests()" 
              class="text-xs font-bold text-onas-ui-text-accent hover:underline flex items-center gap-1.5 bg-transparent border-0 cursor-pointer">
              {{ 'dashboard.view_all' | translate }}
              <i class="pi pi-arrow-right text-[10px]"></i>
            </button>
          </div>

          <!-- Table Container -->
          <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-md">
            <div class="overflow-x-auto w-full">
              <table class="w-full text-start border-collapse">
                <thead>
                  <tr class="border-b border-onas-border-subtle/50 text-start bg-onas-ui-hover/30">
                    <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start text-onas-text-muted">{{ 'gestion_branchements.ref_demande' | translate }}</th>
                    <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start text-onas-text-muted">{{ 'gestion_branchements.demandeur' | translate }}</th>
                    <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start text-onas-text-muted">{{ 'gestion_branchements.arrondissement' | translate }}</th>
                    <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start text-onas-text-muted">{{ 'gestion_branchements.col_date' | translate }}</th>
                    <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-center text-onas-text-muted" style="width: 150px">{{ 'gestion_branchements.statut' | translate }}</th>
                  </tr>
                </thead>
                <tbody>
                  @if (statistics()?.recentRequests && statistics()?.recentRequests?.length > 0) {
                    @for (req of statistics()?.recentRequests; track req.requestNumber) {
                      <tr 
                        (click)="viewRequestDetail(req.id)"
                        class="hover:bg-onas-ui-hover/40 transition-colors border-b border-onas-border-subtle last:border-0 cursor-pointer">
                        <td class="text-xs font-bold text-onas-text-title py-4 px-6 text-start">
                          <div class="flex items-center gap-2.5">
                            <div class="w-7 h-7 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
                              <i class="pi pi-file text-[11px]"></i>
                            </div>
                            <span>{{ req.requestNumber || '-' }}</span>
                          </div>
                        </td>
                        <td class="text-xs text-onas-text-title py-4 px-6 text-start">
                          {{ req.citizenName || '-' }}
                        </td>
                        <td class="text-xs text-onas-text-muted py-4 px-6 text-start">
                          {{ req.arrondissement || '-' }}
                        </td>
                        <td class="text-xs text-onas-text-muted py-4 px-6 text-start">
                          {{ req.depositDate || '-' }}
                        </td>
                        <td class="py-4 px-6 text-center">
                          <span 
                            class="inline-flex items-center rounded-full px-2.5 py-0.5 text-[10px] font-semibold tracking-wide uppercase border"
                            [className]="'inline-flex items-center rounded-full px-2.5 py-0.5 text-[10px] font-semibold tracking-wide uppercase ' + getStatusBadgeClass(req.status)">
                            {{ getStatusLabelKey(req.status) | translate }}
                          </span>
                        </td>
                      </tr>
                    }
                  } @else {
                    <tr>
                      <td colspan="5" class="py-12 text-center text-xs font-medium text-onas-text-muted">
                        <i class="pi pi-inbox text-3xl mb-2.5 block text-onas-text-muted/60"></i>
                        {{ 'dashboard.no_recent_requests' | translate }}
                      </td>
                    </tr>
                  }
                </tbody>
              </table>
            </div>
          </div>
        </div>
      }
    </div>
  `
})
export class Dashboard implements OnInit {
  private readonly dashboardService = inject(DashboardService);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);

  readonly statistics = signal<any>(null);
  readonly loading = signal(true);
  readonly error = signal(false);

  ngOnInit() {
    this.loadDashboardData();
  }

  loadDashboardData() {
    this.loading.set(true);
    this.error.set(false);

    this.dashboardService.getStatistics().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (data) => {
        this.statistics.set(data);
      },
      error: (err) => {
        console.error('Failed to load dashboard statistics:', err);
        this.error.set(true);
      }
    });
  }

  viewAllRequests() {
    this.router.navigate(['/gestion-branchements']);
  }

  viewRequestDetail(id: string) {
    if (id) {
      this.router.navigate(['/gestion-branchements', id]);
    }
  }

  getStatusBadgeClass(status?: string): string {
    const sev = getBranchementStatusSeverity(status);
    switch (sev) {
      case 'success':
        return 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border-emerald-500/20';
      case 'warn':
        return 'bg-amber-500/10 text-amber-600 dark:text-amber-400 border-amber-500/20';
      case 'danger':
        return 'bg-rose-500/10 text-rose-600 dark:text-rose-400 border-rose-500/20';
      case 'info':
      case 'contrast':
        return 'bg-sky-500/10 text-sky-600 dark:text-sky-400 border-sky-500/20';
      default:
        return 'bg-gray-100 text-gray-800 dark:bg-zinc-800 dark:text-zinc-300 border-zinc-700';
    }
  }

  getStatusLabelKey(status?: string): string {
    return getBranchementStatusLabelKey(status);
  }
}
