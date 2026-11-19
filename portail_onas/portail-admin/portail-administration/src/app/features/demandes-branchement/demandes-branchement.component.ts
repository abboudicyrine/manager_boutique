import { Component, OnInit, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, FormControl, ReactiveFormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { AdminBranchementService } from '../../core/services/branchement.service';
import { LanguageService } from '../../core/services/language.service';
import { BranchementAdminListDto } from '../../core/models/branchement.model';
import { getBranchementStatusLabelKey, getBranchementStatusSeverity } from '../../core/constants/branchement.constants';

interface FilterOption {
  labelKey: string;
  value: string | null;
}

@Component({
  selector: 'app-demandes-branchement',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    TranslateModule,
    TableModule,
    TagModule,
    ButtonModule,
    InputTextModule,
    TooltipModule,
    SelectModule,
    DatePickerModule,
    PageHeaderComponent,
    EmptyStateComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen" [dir]="isAr() ? 'rtl' : 'ltr'">
      <app-page-header 
        [title]="'focus' | translate" 
        [subtitle]="'gestion_branchements.subtitle' | translate"
        [dir]="isAr() ? 'rtl' : 'ltr'">
        <div actions class="flex items-center gap-3 w-full sm:w-auto">
          <p-button 
            [label]="'gestion_branchements.btn_export' | translate" 
            icon="pi pi-download" 
            [text]="true"
            severity="secondary" 
            (onClick)="exportCSV()"
            [disabled]="demandes().length === 0"
            styleClass="rounded-xl font-bold px-4 py-2 text-xs w-full sm:w-auto">
          </p-button>
        </div>
      </app-page-header>

      <!-- Premium Government-style Search Panel -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm transition-all duration-300 hover:shadow-md">
        <div class="flex items-center gap-3 mb-6 text-start">
          <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
            <i class="pi pi-search text-sm"></i>
          </div>
          <div class="flex flex-col">
            <h2 class="text-xs font-bold text-onas-text-title leading-tight">{{ 'gestion_branchements.search_title' | translate }}</h2>
            <p class="text-[10px] text-onas-text-muted font-medium">{{ 'gestion_branchements.search_desc' | translate }}</p>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          <!-- Numéro de Demande -->
          <div class="flex flex-col gap-2">
            <label for="search_num" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.ref_demande' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-hashtag"></i>
              <input 
                id="search_num"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.numeroDemande" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'gestion_branchements.ref_demande' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Nom Complet Demandeur -->
          <div class="flex flex-col gap-2">
            <label for="search_demandeur" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.demandeur' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-user"></i>
              <input 
                id="search_demandeur"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.demandeur" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'gestion_branchements.demandeur' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Numéro CIN -->
          <div class="flex flex-col gap-2">
            <label for="search_cin" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.cin' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-id-card"></i>
              <input 
                id="search_cin"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.numPieceIdentite" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'gestion_branchements.cin' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Nature du Branchement -->
          <div class="flex flex-col gap-2">
            <label for="search_nature" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.nature' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-tag"></i>
              <p-select
                id="search_nature"
                [options]="natureOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.nature"
                (onChange)="onNatureChange()"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey | translate }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Catégorie -->
          <div class="flex flex-col gap-2">
            <label for="search_categorie" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.categorie' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-cog"></i>
              <p-select
                id="search_categorie"
                [options]="filteredCategoryOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.categorie"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey | translate }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Statut -->
          <div class="flex flex-col gap-2">
            <label for="search_statut" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.statut' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-verified"></i>
              <p-select
                id="search_statut"
                [options]="statutOptions"
                optionLabel="label"
                optionValue="value"
                [(ngModel)]="searchForm.etat"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.label | translate }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.label | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Arrondissement -->
          <div class="flex flex-col gap-2">
            <label for="search_arrondissement" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.arrondissement' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-map-marker"></i>
              <p-select
                id="search_arrondissement"
                [options]="arrondissementOptions()"
                optionLabel="arrondissement"
                optionValue="arrondissement"
                [(ngModel)]="searchForm.codeArrondissement"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.arrondissement }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  <div class="flex flex-col">
                    <span class="font-bold">{{ option.arrondissement }}</span>
                    <span class="text-[10px] text-onas-text-muted">{{ option.directionRegionale }}</span>
                  </div>
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Date de dépôt -->
          <div class="flex flex-col gap-2">
            <label for="search_date_depot" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.date_depot' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <p-datepicker
                id="search_date_depot"
                [formControl]="dateDepotRange"
                selectionMode="range"
                [readonlyInput]="true"
                [showIcon]="true"
                [showButtonBar]="true"
                appendTo="body"
                dateFormat="dd/mm/yy"
                class="w-full"
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body datepicker-custom"
                [placeholder]="'gestion_branchements.date_depot' | translate"
              ></p-datepicker>
            </div>
          </div>
        </div>

        <!-- Action Buttons Row -->
        <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-6 w-full">
          <p-button 
            [label]="'gestion_branchements.btn_reset' | translate" 
            icon="pi pi-refresh" 
            severity="secondary" 
            [text]="true"
            [disabled]="loading()"
            (onClick)="reset()"
            styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-all duration-300 hover:bg-onas-ui-hover w-full sm:w-auto">
          </p-button>
          <p-button 
            [label]="'gestion_branchements.btn_search' | translate" 
            icon="pi pi-search" 
            severity="primary" 
            [raised]="true"
            [disabled]="loading()"
            (onClick)="triggerSearch()"
            styleClass="rounded-xl font-bold text-xs px-8 py-3 transition-all duration-300 hover:shadow-md w-full sm:w-auto">
          </p-button>
        </div>
      </div>

      <!-- Data Table Card -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg">
        <div class="overflow-x-auto w-full">
          <p-table 
            [value]="demandes()" 
            [loading]="loading()"
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginator]="true"
            [rows]="pageSize"
            [totalRecords]="totalRecords()"
            [lazy]="true"
            (onLazyLoad)="onLazyLoad($event)"
            [rowsPerPageOptions]="[10, 20, 50]"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-lg p-datatable-striped border-0 w-full">
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50 text-start">
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'gestion_branchements.ref_demande' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'gestion_branchements.demandeur' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'gestion_branchements.col_nature' | translate }} / {{ 'gestion_branchements.categorie' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'gestion_branchements.arrondissement' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'gestion_branchements.col_date' | translate }}</th>
                <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'gestion_branchements.statut' | translate }}</th>
                <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider" style="width: 160px">{{ 'gestion_branchements.col_actions' | translate }}</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-demande>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                <!-- N° demande -->
                <td class="text-xs font-bold text-onas-text-title py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'gestion_branchements.ref_demande' | translate }}</span>
                  <div class="flex items-center gap-3">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
                      <i class="pi pi-file text-xs"></i>
                    </div>
                    <span>{{ demande.numeroDemande || '-' }}</span>
                  </div>
                </td>
                <!-- Demandeur -->
                <td class="text-sm font-semibold text-onas-text-body py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'gestion_branchements.demandeur' | translate }}</span>
                  <div class="flex flex-col">
                    <span class="font-bold text-onas-text-title text-xs leading-tight">{{ demande.demandeur || '-' }}</span>
                  </div>
                </td>
                <!-- Nature / Catégorie -->
                <td class="text-xs text-onas-text-body py-5 px-8 text-start font-medium">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'gestion_branchements.nature' | translate }}</span>
                  <div class="flex flex-col gap-1 text-start">
                    <span class="font-extrabold text-onas-text-title text-sm block">
                      {{ ('gestion_branchements.natures.' + demande.nature) | translate }}
                    </span>
                    <span class="text-xs font-semibold text-onas-text-muted block">
                      {{ ('gestion_branchements.categories.' + demande.categorie) | translate }}
                    </span>
                  </div>
                </td>
                <!-- Arrondissement -->
                <td class="text-xs text-onas-text-body py-5 px-8 text-start font-medium">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'gestion_branchements.arrondissement' | translate }}</span>
                  {{ demande.libelleArrondissement || demande.codeArrondissement || '-' }}
                </td>
                <!-- Date dépôt -->
                <td class="text-xs text-onas-text-body py-5 px-8 text-start font-medium">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'gestion_branchements.col_date' | translate }}</span>
                  {{ demande.dateDepot || '-' }}
                </td>
                <!-- Statut -->
                <td class="py-5 px-8 text-center">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'gestion_branchements.statut' | translate }}</span>
                  <p-tag [severity]="getSeverity(demande.statut, demande.etat)" [value]="getStatusLabel(demande.statut, demande.etat) | translate" styleClass="rounded-full px-3 py-1 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
                </td>
                <!-- Actions -->
                <td class="text-center py-5 px-8">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'gestion_branchements.col_actions' | translate }}</span>
                  <div class="flex justify-center">
                    <p-button 
                      [label]="'gestion_branchements.btn_detail' | translate" 
                      icon="pi pi-eye" 
                      [text]="true"
                      severity="secondary" 
                      [routerLink]="['/gestion-branchements', demande.id]"
                      styleClass="rounded-xl font-bold px-3 py-2 text-xs border border-onas-border-card hover:bg-onas-ui-hover">
                    </p-button>
                  </div>
                </td>
              </tr>
            </ng-template>
            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="7" class="p-0 border-0">
                  <app-empty-state 
                    [title]="'gestion_branchements.no_data' | translate" 
                    [description]="'gestion_branchements.no_data_desc' | translate" 
                    icon="pi pi-file">
                  </app-empty-state>
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>
      </div>
    </div>
  `,
  styles: [`
    /* Premium absolute input wrapper */
    .onas-search-input-wrapper {
      position: relative !important;
      width: 100% !important;
      display: flex !important;
      align-items: center !important;
    }
    
    /* Centralized absolute icon */
    .onas-search-input-wrapper i {
      position: absolute !important;
      top: 50% !important;
      transform: translateY(-50%) !important;
      font-size: 0.875rem !important;
      color: var(--onas-text-muted) !important;
      pointer-events: none !important;
      z-index: 10 !important;
      width: 16px !important;
      height: 16px !important;
      display: flex !important;
      align-items: center !important;
      justify-content: center !important;
    }
    
    .onas-search-input {
      width: 100% !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
      transition: all 0.3s ease-in-out !important;
      outline: none !important;
      height: 42px !important;
    }
    
    /* LTR Logic */
    :host-context([dir="ltr"]) .onas-search-input-wrapper i,
    :host:not([dir="rtl"]) .onas-search-input-wrapper i {
      left: 16px !important;
      right: auto !important;
    }
    
    :host-context([dir="ltr"]) .onas-search-input,
    :host:not([dir="rtl"]) .onas-search-input {
      padding-left: 48px !important;
      padding-right: 16px !important;
    }
    
    /* RTL Logic */
    :host-context([dir="rtl"]) .onas-search-input-wrapper i {
      right: 16px !important;
      left: auto !important;
    }
    
    :host-context([dir="rtl"]) .onas-search-input {
      padding-right: 48px !important;
      padding-left: 16px !important;
    }
    
    .onas-search-input:hover {
      border-color: rgba(148, 163, 184, 0.5) !important;
    }
    
    .onas-search-input:focus {
      border-color: var(--onas-ui-text-accent) !important;
      box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.1) !important;
    }

    ::ng-deep .p-paginator {
      display: flex !important;
      flex-wrap: wrap !important;
      justify-content: center !important;
      align-items: center !important;
      gap: 0.35rem !important;
      padding: 1.25rem !important;
      background: transparent !important;
      border-top: 1px solid rgba(226, 232, 240, 0.08) !important;
    }

    ::ng-deep .p-paginator-element {
      min-width: 2.25rem !important;
      height: 2.25rem !important;
      border-radius: 0.75rem !important;
      font-weight: 700 !important;
      font-size: 0.75rem !important;
      color: var(--onas-text-body) !important;
      border: 1px solid transparent !important;
      display: inline-flex !important;
      align-items: center !important;
      justify-content: center !important;
      transition: all 0.2s ease-in-out !important;
      background: transparent !important;
    }

    ::ng-deep .p-paginator-element:hover:not(.p-disabled):not(.p-highlight) {
      background: var(--onas-ui-hover) !important;
      border-color: var(--onas-border-card) !important;
      color: var(--onas-ui-text-accent) !important;
    }

    ::ng-deep .p-paginator-page.p-highlight {
      background: var(--onas-primary) !important;
      color: #ffffff !important;
      border-color: var(--onas-primary) !important;
      box-shadow: 0 4px 12px rgba(59, 130, 246, 0.2) !important;
    }

    ::ng-deep .p-paginator-current {
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      color: var(--onas-text-muted) !important;
      margin-inline-end: auto !important;
    }

    ::ng-deep .p-paginator-rpp-select {
      margin-inline-start: auto !important;
      border-radius: 0.75rem !important;
      border-color: var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      font-size: 0.75rem !important;
    }

    @media (max-width: 768px) {
      ::ng-deep .p-paginator {
        flex-direction: column !important;
        gap: 1rem !important;
        padding: 1.5rem 1rem !important;
      }
      ::ng-deep .p-paginator-current,
      ::ng-deep .p-paginator-rpp-select {
        margin-inline: 0 !important;
        text-align: center !important;
        width: 100% !important;
        display: flex !important;
        justify-content: center !important;
      }
    }

    ::ng-deep .p-datepicker {
      width: 100% !important;
    }
    ::ng-deep .p-datepicker input,
    ::ng-deep .p-datepicker-input {
      width: 100% !important;
      height: 42px !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
    }
  `]
})
export class DemandesBranchementComponent implements OnInit {
  private readonly branchementService = inject(AdminBranchementService);
  private readonly languageService = inject(LanguageService);
  private readonly messageService = inject(MessageService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  dateDepotRange = new FormControl<[Date | null, Date | null]>([null, null]);

  searchForm = {
    numeroDemande: '',
    demandeur: '',
    numPieceIdentite: '',
    nature: null as string | null,
    categorie: null as string | null,
    etat: 'ALL',
    codeArrondissement: 'ALL',
    dateDebut: '',
    dateFin: ''
  };

  readonly natureOptions: FilterOption[] = [
    { labelKey: 'common.all', value: null },
    { labelKey: 'gestion_branchements.natures.SIMPLE_BRANCHEMENT', value: 'SIMPLE_BRANCHEMENT' },
    { labelKey: 'gestion_branchements.natures.LOTISSEMENT', value: 'LOTISSEMENT' }
  ];

  readonly allCategoryOptions: FilterOption[] = [
    { labelKey: 'common.all', value: null },
    { labelKey: 'gestion_branchements.categories.INDIVIDUEL_ONAS', value: 'INDIVIDUEL_ONAS' },
    { labelKey: 'gestion_branchements.categories.INDIVIDUEL_SONEDE', value: 'INDIVIDUEL_SONEDE' },
    { labelKey: 'gestion_branchements.categories.INDUSTRIEL_TOURISTIQUE', value: 'INDUSTRIEL_TOURISTIQUE' },
    { labelKey: 'gestion_branchements.categories.BON_COMMANDE', value: 'BON_COMMANDE' },
    { labelKey: 'gestion_branchements.categories.LOTISSEMENT', value: 'LOTISSEMENT' }
  ];

  get filteredCategoryOptions(): FilterOption[] {
    const nature = this.searchForm.nature;

    if (nature === 'SIMPLE_BRANCHEMENT') {
      return this.allCategoryOptions.filter(option =>
        option.value === null ||
        option.value === 'INDIVIDUEL_ONAS' ||
        option.value === 'INDIVIDUEL_SONEDE' ||
        option.value === 'INDUSTRIEL_TOURISTIQUE' ||
        option.value === 'BON_COMMANDE'
      );
    }

    if (nature === 'LOTISSEMENT') {
      return this.allCategoryOptions.filter(option =>
        option.value === null ||
        option.value === 'LOTISSEMENT'
      );
    }

    return this.allCategoryOptions;
  }

  onNatureChange(): void {
    const validValues = this.filteredCategoryOptions.map(option => option.value);

    if (!validValues.includes(this.searchForm.categorie)) {
      this.searchForm.categorie = null;
    }

    if (this.searchForm.nature === 'LOTISSEMENT') {
      this.searchForm.categorie = 'LOTISSEMENT';
    }
  }

  readonly statutOptions = [
    { label: 'common.all', value: 'ALL' },
    { label: 'gestion_branchements.status.en_cours', value: '2' },
    { label: 'gestion_branchements.status.validee', value: '3' },
    { label: 'gestion_branchements.status.paiement_confirme', value: '10' },
    { label: 'gestion_branchements.status.attente_complement', value: '5' },
    { label: 'gestion_branchements.status.rejetee', value: '4' }
  ];

  readonly arrondissementOptions = signal<any[]>([
    { codePostal: '', arrondissement: 'Tous', directionRegionale: '' }
  ]);

  readonly demandes = signal<BranchementAdminListDto[]>([]);
  readonly loading = signal(false);
  readonly hasSearched = signal(false);

  // Pagination parameters
  currentPage = 1;
  pageSize = 10;
  readonly totalRecords = signal(0);

  ngOnInit() {
    this.loadArrondissements();
  }

  isAr(): boolean {
    return this.languageService.currentLang() === 'ar';
  }

  loadArrondissements() {
    this.branchementService.getArrondissements().pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: (list) => {
        const arrs = list || [];
        this.arrondissementOptions.set([
          { codePostal: '', arrondissement: 'Tous', directionRegionale: '' },
          ...arrs
        ]);
      },
      error: (err) => {
        console.warn('Failed to load arrondissements from server. Using default option.', err);
        this.messageService.add({
          severity: 'warn',
          summary: this.translate.instant('common.warning') || 'Attention',
          detail: this.translate.instant('gestion_branchements.errors.arrondissement_load_failed') || 'Impossible de charger la liste des arrondissements.'
        });
        this.arrondissementOptions.set([
          { codePostal: '', arrondissement: 'Tous', directionRegionale: '' }
        ]);
      }
    });
  }

  onLazyLoad(event: any) {
    this.currentPage = Math.floor(event.first / event.rows) + 1;
    this.pageSize = event.rows;
    this.search();
  }

  triggerSearch() {
    this.currentPage = 1;
    this.search();
  }

  search() {
    this.loading.set(true);

    const criteria: any = {
      page: this.currentPage,
      pageSize: this.pageSize
    };
    if (this.searchForm.numeroDemande) criteria.numeroDemande = this.searchForm.numeroDemande.trim();
    if (this.searchForm.demandeur) criteria.demandeur = this.searchForm.demandeur.trim();
    if (this.searchForm.numPieceIdentite) criteria.numeroPieceIdentite = this.searchForm.numPieceIdentite.trim();
    if (this.searchForm.nature !== null) criteria.nature = this.searchForm.nature;
    if (this.searchForm.categorie !== null) criteria.categorie = this.searchForm.categorie;
    if (this.searchForm.etat !== 'ALL') criteria.statut = this.searchForm.etat;
    if (this.searchForm.codeArrondissement !== 'ALL') criteria.arrondissement = this.searchForm.codeArrondissement;
    const range = this.dateDepotRange.value;
    if (range) {
      if (range[0]) criteria.dateDu = this.formatDate(range[0]);
      if (range[1]) criteria.dateAu = this.formatDate(range[1]);
    }

    this.branchementService.search(criteria).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (res) => {
        this.hasSearched.set(true);
        this.demandes.set(res?.items || []);
        this.totalRecords.set(res?.totalCount || 0);
      },
      error: (err) => {
        this.hasSearched.set(true);
        console.error('Failed to load demands:', err);
        this.demandes.set([]);
        this.totalRecords.set(0);
        this.messageService.add({ 
          severity: 'error', 
          summary: this.isAr() ? 'خطأ' : 'Erreur', 
          detail: this.isAr() ? 'فشل في تحميل مطالب الربط' : 'Impossible de charger les demandes de branchement' 
        });
      }
    });
  }

  reset() {
    this.searchForm.numeroDemande = '';
    this.searchForm.demandeur = '';
    this.searchForm.numPieceIdentite = '';
    this.searchForm.nature = null;
    this.searchForm.categorie = null;
    this.searchForm.etat = 'ALL';
    this.searchForm.codeArrondissement = 'ALL';
    this.searchForm.dateDebut = '';
    this.searchForm.dateFin = '';
    this.dateDepotRange.setValue([null, null]);
    this.triggerSearch();
  }

  private formatDate(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  exportCSV() {
    const records = this.demandes();
    if (records.length === 0) return;

    const headers = ['N° Demande', 'Demandeur', 'Nature', 'Catégorie', 'Arrondissement', 'Date Dépôt', 'Statut'];
    const rows = records.map(b => [
      `"${b.numeroDemande || ''}"`,
      `"${b.demandeur || ''}"`,
      `"${this.getNatureLabel(b.nature)}"`,
      `"${this.getCategorieLabel(b.categorie)}"`,
      `"${b.libelleArrondissement || b.codeArrondissement || ''}"`,
      `"${b.dateDepot || ''}"`,
      `"${this.translateStatusLabel(b.statut, b.etat)}"`
    ]);

    const csvContent = '\uFEFF' + [headers.join(','), ...rows.map(e => e.join(','))].join('\n');
    const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.setAttribute('href', url);
    link.setAttribute('download', `branchements_onas_${new Date().toISOString().slice(0, 10)}.csv`);
    link.style.visibility = 'hidden';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  getSeverity(statut?: string, etat?: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | undefined {
    const val = (etat !== undefined && etat !== null && etat !== '') ? etat : statut;
    const sev = getBranchementStatusSeverity(val);
    return sev === 'contrast' ? 'info' : (sev === 'secondary' ? 'secondary' : sev);
  }

  getStatusLabel(statut?: string, etat?: string): string {
    const val = (etat !== undefined && etat !== null && etat !== '') ? etat : statut;
    return getBranchementStatusLabelKey(val);
  }

  translateStatusLabel(statut?: string, etat?: string): string {
    const key = this.getStatusLabel(statut, etat);
    return this.translate.instant(key);
  }

  getNatureLabel(nature: string): string {
    const keys: { [key: string]: string } = {
      'SIMPLE_BRANCHEMENT': 'gestion_branchements.natures.SIMPLE_BRANCHEMENT',
      'DEUXIEME_BRANCHEMENT': 'gestion_branchements.natures.DEUXIEME_BRANCHEMENT',
      'LOTISSEMENT': 'gestion_branchements.natures.LOTISSEMENT'
    };
    return this.translate.instant(keys[nature] || nature);
  }

  getCategorieLabel(categorie: string): string {
    const keys: { [key: string]: string } = {
      'PARTICULIER': 'gestion_branchements.categories.PARTICULIER',
      'COMMERCIAL': 'gestion_branchements.categories.COMMERCIAL',
      'INDUSTRIEL': 'gestion_branchements.categories.INDUSTRIEL',
      'TOURISTIQUE': 'gestion_branchements.categories.TOURISTIQUE',
      'BUREAU': 'gestion_branchements.categories.BUREAU',
      'DEPOT': 'gestion_branchements.categories.DEPOT',
      'ATELIER': 'gestion_branchements.categories.ATELIER',
      'ADMINISTRATION': 'gestion_branchements.categories.ADMINISTRATION',
      'AUTRE': 'gestion_branchements.categories.AUTRE',
      'INDIVIDUEL_ONAS': 'gestion_branchements.categories.INDIVIDUEL_ONAS',
      'INDIVIDUEL_SONEDE': 'gestion_branchements.categories.INDIVIDUEL_SONEDE',
      'INDUSTRIEL_TOURISTIQUE': 'gestion_branchements.categories.INDUSTRIEL_TOURISTIQUE',
      'BON_COMMANDE': 'gestion_branchements.categories.BON_COMMANDE',
      'LOTISSEMENT': 'gestion_branchements.categories.LOTISSEMENT'
    };
    return this.translate.instant(keys[categorie] || categorie);
  }
}
