import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { FacturesStore } from './store/factures.store';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { SkeletonModule } from 'primeng/skeleton';
import { SelectButtonModule } from 'primeng/selectbutton';
import { FormsModule } from '@angular/forms';

@Component({
  selector: 'app-factures',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    TableModule,
    ButtonModule,
    CardModule,
    TagModule,
    TooltipModule,
    PageHeaderComponent,
    EmptyStateComponent,
    SkeletonModule,
    SelectButtonModule,
    FormsModule
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'menu.factures' | translate" 
        [subtitle]="'stats.lbl-list-impayees' | translate">
        <div actions>
            <p-selectButton 
                [options]="filterOptions" 
                [(ngModel)]="selectedFilter" 
                optionLabel="label" 
                optionValue="value"
                styleClass="rounded-xl overflow-hidden shadow-sm">
            </p-selectButton>
        </div>
      </app-page-header>

      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden flex flex-col h-full transition-all hover:shadow-lg">
        <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex justify-between items-center">
          <div class="flex items-center gap-3">
            <div class="w-10 h-10 bg-red-50 dark:bg-red-500/10 rounded-xl flex items-center justify-center">
              <i class="pi pi-wallet text-red-600 dark:text-red-400"></i>
            </div>
            <h3 class="text-lg font-black text-onas-text-title tracking-tight">{{ 'stats.lbl-list-impayees' | translate }}</h3>
          </div>
          
          <div class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest bg-onas-bg-soft px-3 py-1 rounded-full">
            {{ store.impayeesList().length }} {{ 'lbl_total' | translate }}
          </div>
        </div>

        <div class="flex-grow overflow-auto min-h-[400px]">
          @if (store.loading()) {
            <div class="p-6 flex flex-col gap-4">
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
            </div>
          } @else {
            <p-table 
              [value]="store.impayeesList()" 
              [responsiveLayout]="'stack'" 
              [breakpoint]="'960px'"
              [paginator]="true" 
              [rows]="10"
              [paginatorDropdownAppendTo]="'body'"
              styleClass="p-datatable-sm p-datatable-striped border-0">
              <ng-template pTemplate="header">
                <tr class="border-b border-onas-border-card/50">
                  <th class="py-5 px-6">{{ 'stats.impayees.col-num' | translate }}</th>
                  <th class="py-5 px-6">{{ 'stats.impayees.col-type' | translate }}</th>
                  <th class="py-5 px-6">{{ 'stats.impayees.col-date' | translate }}</th>
                  <th class="text-right py-5 px-6">{{ 'stats.impayees.col-montHT' | translate }}</th>
                  <th class="text-right py-5 px-6">{{ 'stats.impayees.col-montTVA' | translate }}</th>
                  <th class="text-right py-5 px-6">{{ 'stats.impayees.col-montTTC' | translate }}</th>
                  <th class="text-right py-5 px-6">{{ 'stats.impayees.col-reste' | translate }}</th>
                  <th class="text-center py-5 px-6" style="width: 100px">{{ 'police.col-actions' | translate }}</th>
                </tr>
              </ng-template>
              <ng-template pTemplate="body" let-facture>
                <tr class="hover:bg-onas-ui-hover/10 transition-colors border-b border-onas-border-card/30 last:border-0">
                  <td class="text-sm font-black text-onas-text-title py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-num' | translate }}</span>
                    {{ facture.idFactBase }}
                  </td>
                  <td class="text-sm text-onas-text-body py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-type' | translate }}</span>
                    {{ facture.type }}
                  </td>
                  <td class="text-sm text-onas-text-muted py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-date' | translate }}</span>
                    {{ facture.dateOff }}
                  </td>
                  <td class="text-sm text-onas-text-body py-4 px-6 text-right lg:text-right">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-montHT' | translate }}</span>
                    {{ facture.mntHTFormated }}
                  </td>
                  <td class="text-sm text-onas-text-body py-4 px-6 text-right lg:text-right">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-montTVA' | translate }}</span>
                    {{ facture.mntTVAFormated }}
                  </td>
                  <td class="text-sm text-onas-text-body py-4 px-6 text-right lg:text-right">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-montTTC' | translate }}</span>
                    {{ facture.mntTTCFormated }}
                  </td>
                  <td class="text-sm font-black text-red-600 dark:text-red-400 py-4 px-6 text-right lg:text-right bg-red-50/30 dark:bg-red-900/5">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.impayees.col-reste' | translate }}</span>
                    {{ facture.mntRSTFormated }}
                  </td>
                  <td class="text-center py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'police.col-actions' | translate }}</span>
                    <div class="flex justify-center lg:justify-center">
                      <p-button 
                        icon="pi pi-credit-card" 
                        [text]="true" 
                        severity="primary" 
                        [pTooltip]="'btn_valider' | translate"
                        styleClass="rounded-xl w-10 h-10">
                      </p-button>
                    </div>
                  </td>
                </tr>
              </ng-template>
              <ng-template pTemplate="emptymessage">
                <tr>
                  <td colspan="8" class="p-0">
                    <app-empty-state 
                      [title]="'lbl_no_data' | translate" 
                      [description]="'police.empty_desc' | translate" 
                      icon="pi pi-wallet" />
                  </td>
                </tr>
              </ng-template>
            </p-table>
          }
        </div>
      </div>
    </div>
  `
})
export class FacturesComponent implements OnInit {
  protected store = inject(FacturesStore);

  selectedFilter = 'impayees';
  filterOptions = [
      { label: 'Impayées', value: 'impayees' },
      { label: 'Toutes', value: 'all' }
  ];

  ngOnInit() {
    this.store.loadImpayees();
  }
}
