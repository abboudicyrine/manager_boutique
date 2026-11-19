import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { SkeletonModule } from 'primeng/skeleton';
import { MessageModule } from 'primeng/message';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { OnasStatsWidget } from '../../dashboard/components/onas-stats-widget';
import { PointsDeComptageService } from '../services/points-de-comptage.service';
import { DashboardStore } from '../../../core/store/dashboard.store';
import { PointsDeComptage } from '../models/points-de-comptage.model';
import { finalize } from 'rxjs';

@Component({
  selector: 'app-historique',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    TranslateModule,
    TableModule,
    ButtonModule,
    CardModule,
    SkeletonModule,
    MessageModule,
    PageHeaderComponent,
    EmptyStateComponent,
    OnasStatsWidget
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'histo.tab-tlt-fact' | translate" 
        [subtitle]="pointsDeComptage()?.nameProp ?? ''">
        <div actions>
          <p-button 
            [label]="'lnk_retour' | translate" 
            icon="pi pi-arrow-left" 
            [routerLink]="['/polices']"
            severity="secondary" 
            [text]="true"
            styleClass="rounded-xl font-bold">
          </p-button>
        </div>
      </app-page-header>

      <!-- Stats Row -->
      <app-onas-stats-widget />

      @if (loading()) {
        <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
          <p-skeleton height="150px" styleClass="rounded-2xl" />
          <p-skeleton height="150px" styleClass="rounded-2xl" />
        </div>
        <p-skeleton height="400px" styleClass="rounded-2xl mt-8" />
      } @else if (error()) {
          <div class="mb-6">
              <p-message severity="error" [text]="'dashboard.error' | translate" styleClass="w-full shadow-lg" />
          </div>
      } @else if (pointsDeComptage(); as pdc) {
        <!-- Info Cards -->
        <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
          <div class="bg-onas-bg-card shadow-sm rounded-2xl p-6 border border-onas-border-card transition-all hover:border-onas-primary/30">
            <h3 class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest mb-4 flex items-center gap-2">
              <i class="pi pi-info-circle text-onas-primary"></i>
              {{ 'histo.crd-tit-branch' | translate }}
            </h3>
            <div class="flex flex-col gap-2">
              <span class="text-lg font-black text-onas-text-title">{{ pdc.nameProp }}</span>
              <div class="flex items-center gap-2 text-sm text-onas-text-body">
                <i class="pi pi-map-marker text-onas-primary"></i>
                {{ pdc.adresse }}
              </div>
            </div>
          </div>

          <div class="bg-onas-bg-card shadow-sm rounded-2xl p-6 border border-onas-border-card transition-all hover:border-onas-primary/30">
            <h3 class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest mb-4 flex items-center gap-2">
              <i class="pi pi-file text-onas-primary"></i>
              {{ 'histo.crd-cont-tlt' | translate }}
            </h3>
            <div class="flex flex-col gap-2">
              <div class="flex items-baseline gap-2">
                <span class="text-[10px] font-bold text-onas-text-muted uppercase tracking-tighter">{{ 'histo.crd-cont-num' | translate }}</span>
                <span class="text-lg font-black text-onas-text-title">{{ pdc.abonnement?.reference }}</span>
              </div>
              <div class="flex flex-col gap-1 text-sm text-onas-text-body">
                <div class="flex items-center gap-2">
                  <b class="text-[10px] font-bold text-onas-text-muted uppercase min-w-[60px]">{{ 'histo.crd-cont-abonne' | translate }}</b> 
                  <span class="font-medium text-onas-text-title">{{ pdc.abonnement?.nameAbonne }}</span>
                </div>
                <div class="flex items-center gap-2">
                  <b class="text-[10px] font-bold text-onas-text-muted uppercase min-w-[60px]">{{ 'histo.crd-cont-payeur' | translate }}</b> 
                  <span class="font-medium text-onas-text-title">{{ pdc.abonnement?.namePayeur }}</span>
                </div>
              </div>
            </div>
          </div>
        </div>

        <!-- Invoices Table -->
        <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden mt-4">
          <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex items-center gap-3">
            <div class="w-10 h-10 bg-onas-ui-hover rounded-xl flex items-center justify-center">
              <i class="pi pi-wallet text-onas-ui-text-accent"></i>
            </div>
            <h3 class="text-lg font-black text-onas-text-title tracking-tight">{{ 'histo.tab-tlt-fact' | translate }}</h3>
          </div>
          <p-table 
            [value]="pdc.listFacture" 
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginator]="true" 
            [rows]="10"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-sm p-datatable-striped border-0">
            <ng-template pTemplate="header">
              <tr>
                <th class="py-5 px-6">{{ 'histo.col-num' | translate }}</th>
                <th class="py-5 px-6">{{ 'histo.col-type' | translate }}</th>
                <th class="py-5 px-6">{{ 'histo.col-date' | translate }}</th>
                <th class="py-5 px-6">
                  {{ isSonede() ? ('histo.col-monpuit' | translate) : ('histo.col-montHT' | translate) }}
                </th>
                <th class="py-5 px-6">
                  {{ isSonede() ? ('histo.col-nbreechrest' | translate) : ('histo.col-montTVA' | translate) }}
                </th>
                <th class="py-5 px-6">
                  {{ isSonede() ? ('histo.col-facilbr' | translate) : ('histo.col-montTTC' | translate) }}
                </th>
                <th class="py-5 px-6">
                  {{ isSonede() ? ('histo.col-totonas' | translate) : ('histo.col-reste' | translate) }}
                </th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-facture>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle">
                <td class="text-sm font-black text-onas-text-title py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-num' | translate }}</span>
                  {{ facture.idFactBase }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-type' | translate }}</span>
                  {{ facture.type }}
                </td>
                <td class="text-sm text-onas-text-muted py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-date' | translate }}</span>
                  {{ facture.dateOff }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ isSonede() ? ('histo.col-monpuit' | translate) : ('histo.col-montHT' | translate) }}</span>
                  {{ facture.mntHTFormated }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ isSonede() ? ('histo.col-nbreechrest' | translate) : ('histo.col-montTVA' | translate) }}</span>
                  {{ facture.mntTVAFormated }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ isSonede() ? ('histo.col-facilbr' | translate) : ('histo.col-montTTC' | translate) }}</span>
                  {{ facture.mntTTCFormated }}
                </td>
                <td class="text-sm font-bold text-onas-text-title py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ isSonede() ? ('histo.col-totonas' | translate) : ('histo.col-reste' | translate) }}</span>
                  {{ facture.mntRSTFormated }}
                </td>
              </tr>
            </ng-template>
            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="7" class="p-0">
                  <app-empty-state 
                    [title]="'lbl_no_data' | translate" 
                    [description]="'police.empty_desc' | translate" />
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>

        <!-- Dossiers Table -->
        <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden mt-8">
          <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex items-center gap-3">
            <div class="w-10 h-10 bg-orange-50 dark:bg-orange-500/10 rounded-xl flex items-center justify-center">
              <i class="pi pi-comments text-orange-600 dark:text-orange-400"></i>
            </div>
            <h3 class="text-lg font-black text-onas-text-title tracking-tight">{{ 'histo.tab-tlt-dos' | translate }}</h3>
          </div>
          <p-table 
            [value]="pdc.listHistoReclamation" 
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginator]="true" 
            [rows]="10"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-sm p-datatable-striped border-0">
            <ng-template pTemplate="header">
              <tr>
                <th class="py-5 px-6">{{ 'histo.col-num' | translate }}</th>
                <th class="py-5 px-6">{{ 'histo.col-type' | translate }}</th>
                <th class="py-5 px-6">{{ 'histo.col-date' | translate }}</th>
                <th class="py-5 px-6">{{ 'histo.col-etat' | translate }}</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-rec>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle">
                <td class="text-sm font-black text-onas-text-title py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-num' | translate }}</span>
                  {{ rec.numero }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-type' | translate }}</span>
                  {{ rec.type }}
                </td>
                <td class="text-sm text-onas-text-muted py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-date' | translate }}</span>
                  {{ rec.datecreation }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'histo.col-etat' | translate }}</span>
                  {{ rec.etapeencours }}
                </td>
              </tr>
            </ng-template>
            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="4" class="p-0">
                  <app-empty-state 
                    [title]="'lbl_no_data' | translate" 
                    [description]="'police.empty_desc' | translate" />
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>
      }
    </div>
  `
})
export class HistoriqueComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private pdcService = inject(PointsDeComptageService);
  protected dashboardStore = inject(DashboardStore);

  protected pointsDeComptage = signal<PointsDeComptage | null>(null);
  protected loading = signal<boolean>(false);
  protected error = signal<string | null>(null);
  
  protected isSonede = computed(() => {
    const pdc = this.pointsDeComptage();
    return pdc?.abonnement?.idBase?.startsWith('SND') ?? false;
  });

  ngOnInit() {
    // Refresh stats if needed
    if (!this.dashboardStore.hasSummary()) {
      this.dashboardStore.loadDashboardData();
    }

    this.route.paramMap.subscribe(params => {
      const id = params.get('id');
      if (id) {
        this.loadHistory(id);
      }
    });
  }

  private loadHistory(id: string) {
    this.loading.set(true);
    this.error.set(null);
    this.pdcService.getByIdWithAllDetails2(id)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (data) => this.pointsDeComptage.set(data),
        error: (err) => {
          this.error.set(err.message || 'Failed to load history');
          console.error('Load History Error:', err);
        }
      });
  }
}
