import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { DialogModule } from 'primeng/dialog';
import { TagModule } from 'primeng/tag';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { SelectModule } from 'primeng/select';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { BranchementService } from './services/branchement.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { Router, ActivatedRoute } from '@angular/router';
import { BranchementStore } from './store/branchement.store';
import { PieceJointeMeta } from './models/branchement.models';
import { finalize } from 'rxjs/operators';
import { ToastModule } from 'primeng/toast';
import { MessageService, ConfirmationService } from 'primeng/api';
import { PaiementDevisService } from './paiement-devis/services/paiement-devis.service';
import { getBranchementStatusLabel, getBranchementStatusSeverity, getDocumentStatusLabel, getDocumentStatusSeverity, getPaymentStatusLabel, getPaymentStatusSeverity } from '../../core/constants/branchement.constants';
import { BranchementStatusSummaryComponent } from '../../shared/components/branchement-status-summary.component';

@Component({
  selector: 'app-suivi-demandes',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    BranchementStatusSummaryComponent,
    TableModule,
    ButtonModule,
    DialogModule,
    TagModule,
    InputTextModule,
    TooltipModule,
    SelectModule,
    FormsModule,
    ReactiveFormsModule,
    PageHeaderComponent,
    EmptyStateComponent,
    ToastModule
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen" [dir]="isAr() ? 'rtl' : 'ltr'" [ngClass]="{'rtl': isAr()}">
      <!-- Page Header -->
      <app-page-header 
        [title]="'suivi_branchement.title' | translate" 
        [subtitle]="'suivi_branchement.subtitle' | translate" />

      <!-- Premium Government-style Search Panel V2 -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm transition-all duration-300 hover:shadow-md animate-fadein">
        <div class="flex items-center gap-3 mb-6 text-start" [ngClass]="{'justify-start text-right': isAr()}">
          <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
            <i class="pi pi-search text-sm"></i>
          </div>
          <div class="flex flex-col text-start">
            <h2 class="text-xs font-bold text-onas-text-title leading-tight">{{ 'suivi_branchement.search' | translate }}</h2>
            <p class="text-[10px] text-onas-text-muted font-medium">{{ 'suivi_branchement.search_desc' | translate }}</p>
          </div>
        </div>

        <form [formGroup]="filterForm" (ngSubmit)="onSearch()">
          <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6 text-start">
            
            <!-- Référence demande -->
            <div class="flex flex-col gap-2">
              <label for="search_ref" class="text-[11px] font-bold text-onas-text-title">{{ 'suivi_branchement.ref_demande' | translate }}</label>
              <div class="onas-search-input-wrapper">
                <i class="pi pi-hashtag"></i>
                <input 
                  id="search_ref"
                  pInputText 
                  type="text" 
                  formControlName="numeroDemande" 
                  placeholder="Ex: BR-..." 
                  class="onas-search-input" 
                />
              </div>
            </div>

            <!-- Référence contrat / SONEDE -->
            <div class="flex flex-col gap-2">
              <label for="search_contrat" class="text-[11px] font-bold text-onas-text-title">{{ 'suivi_branchement.ref_contrat' | translate }}</label>
              <div class="onas-search-input-wrapper">
                <i class="pi pi-file"></i>
                <input 
                  id="search_contrat"
                  pInputText 
                  type="text" 
                  formControlName="contrat" 
                  placeholder="Ex: 123456" 
                  class="onas-search-input" 
                />
              </div>
            </div>

            <!-- Nature -->
            <div class="flex flex-col gap-2">
              <label for="search_nature" class="text-[11px] font-bold text-onas-text-title">{{ 'suivi_branchement.nature' | translate }}</label>
              <div class="onas-search-input-wrapper">
                <i class="pi pi-tag"></i>
                <p-select
                  id="search_nature"
                  [options]="natureOptions"
                  optionLabel="label"
                  optionValue="value"
                  formControlName="nature"
                  class="onas-search-input" 
                  styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
                >
                  <ng-template pTemplate="selectedItem" let-selectedOption>
                    <div class="flex items-center justify-start w-full mt-1">
                      {{ selectedOption.label }}
                    </div>
                  </ng-template>
                  <ng-template pTemplate="item" let-option>
                    {{ option.label }}
                  </ng-template>
                </p-select>
              </div>
            </div>

            <!-- Statut -->
            <div class="flex flex-col gap-2">
              <label for="search_etat" class="text-[11px] font-bold text-onas-text-title">{{ 'suivi_branchement.statut' | translate }}</label>
              <div class="onas-search-input-wrapper">
                <i class="pi pi-verified"></i>
                <p-select
                  id="search_etat"
                  [options]="statusOptions"
                  optionLabel="label"
                  optionValue="value"
                  formControlName="etat"
                  class="onas-search-input" 
                  styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
                >
                  <ng-template pTemplate="selectedItem" let-selectedOption>
                    <div class="flex items-center justify-start w-full mt-1">
                      {{ selectedOption.label }}
                    </div>
                  </ng-template>
                  <ng-template pTemplate="item" let-option>
                    {{ option.label }}
                  </ng-template>
                </p-select>
              </div>
            </div>

          </div>

          <!-- Action Buttons Row -->
          <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-6 w-full">
            <p-button 
              [label]="isAr() ? 'إعادة تعيين' : 'Réinitialiser'" 
              icon="pi pi-refresh" 
              severity="secondary" 
              [text]="true"
              [disabled]="loading()"
              (onClick)="onReset()"
              styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-all duration-300 hover:bg-onas-ui-hover w-full sm:w-auto">
            </p-button>
            <p-button 
              [label]="isAr() ? 'بحث' : 'Rechercher'" 
              icon="pi pi-search" 
              severity="primary" 
              [raised]="true"
              [disabled]="loading()"
              (onClick)="onSearch()"
              styleClass="rounded-xl font-bold text-xs px-8 py-3 transition-all duration-300 hover:shadow-md w-full sm:w-auto">
            </p-button>
          </div>
        </form>
      </div>

      <!-- Data Table Card -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg">
        
        @if (loading()) {
          <div class="flex justify-center items-center py-20">
            <i class="pi pi-spin pi-spinner text-4xl text-[#09549e]"></i>
          </div>
        } @else if (demandes().length === 0) {
          <app-empty-state 
            [title]="isAr() ? 'لا توجد طلبات' : 'Aucune demande'" 
            [description]="isAr() ? 'لم يتم العثور على أي طلب ربط.' : 'Aucune demande de branchement trouvée.'" />
        } @else {
          <p-table 
            [value]="demandes()" 
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginator]="true"
            [rows]="10"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-lg p-datatable-striped border-0">
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50 text-start">
                <th class="py-6 px-8 text-start">{{ 'suivi_branchement.ref_demande' | translate }}</th>
                <th class="py-6 px-8 text-start">{{ 'suivi_branchement.date_depot' | translate }}</th>
                <th class="py-6 px-8 text-start">{{ 'suivi_branchement.nature' | translate }}</th>
                <th class="py-6 px-8 text-start">{{ 'suivi_branchement.statut' | translate }}</th>
                <th class="text-center py-6 px-8" style="width: 140px">{{ 'suivi_branchement.actions' | translate }}</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-demande>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                
                <!-- Référence -->
                <td class="text-base font-black text-onas-text-title py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'suivi_branchement.ref_demande' | translate }}</span>
                  <div class="flex items-center gap-4">
                    <div class="w-10 h-10 rounded-xl bg-onas-ui-hover flex items-center justify-center">
                      <i class="pi pi-map-marker text-onas-ui-text-accent text-sm"></i>
                    </div>
                    <span>{{ demande.numeroDemande || (isAr() ? 'في انتظار المرفقات' : 'En attente de pièces jointes') }}</span>
                  </div>
                </td>

                <!-- Date dépôt -->
                <td class="text-sm text-onas-text-body py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'suivi_branchement.date_depot' | translate }}</span>
                  {{ demande.dateCreation || '-' }}
                </td>

                <!-- Nature -->
                <td class="text-sm text-onas-text-body py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'suivi_branchement.nature' | translate }}</span>
                  {{ getNatureLabel(demande.nature) }}
                </td>

                <!-- Statut Badge -->
                <td class="text-sm py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'suivi_branchement.statut' | translate }}</span>
                  <div class="flex items-center">
                    <p-tag [value]="getStatusLabel(demande.status, demande.etat)" [severity]="getStatusSeverity(demande.etat)" [rounded]="true" styleClass="font-bold text-xs px-3 py-1" />
                  </div>
                </td>

                <!-- Actions -->
                <td class="text-center py-5 px-8">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'suivi_branchement.actions' | translate }}</span>
                  <div class="flex justify-center gap-3">
                    @if (demande.etat !== '1' && demande.etat !== '0') {
                      <button 
                        pButton 
                        icon="pi pi-eye" 
                        class="p-button-rounded p-button-text p-button-secondary w-10 h-10"
                        [pTooltip]="isAr() ? 'معاينة التفاصيل' : 'Voir détail'"
                        (click)="viewDetail(demande.id)">
                      </button>
                    }
                    @if (demande.etat === '1' || demande.etat === '0') {
                      <button 
                        pButton 
                        icon="pi pi-play" 
                        class="p-button-rounded p-button-text p-button-primary w-10 h-10 animate-pulse"
                        [pTooltip]="isAr() ? 'متابعة' : 'Continuer'"
                        (click)="continueDemande(demande.id)">
                      </button>
                    }
                  </div>
                </td>
              </tr>
            </ng-template>
          </p-table>
        }
      </div>
    </div>

    <!-- Detail Dialog -->
    <p-dialog 
      [(visible)]="detailVisible" 
      [header]="'suivi_branchement.detail_title' | translate" 
      [modal]="true" 
      [style]="{ width: '90vw', maxWidth: '850px' }"
      [draggable]="false"
      [resizable]="false"
      (onHide)="onDetailDialogHide()"
      styleClass="rounded-2xl overflow-hidden shadow-2xl"
      [dir]="isAr() ? 'rtl' : 'ltr'">
      
      @if (loadingDetail()) {
        <div class="flex justify-center items-center py-20">
          <i class="pi pi-spin pi-spinner text-4xl text-[#09549e]"></i>
        </div>
      } @else if (selectedDemande()) {
        <div class="flex flex-col gap-6 py-2 px-1 text-start font-sans" [dir]="isAr() ? 'rtl' : 'ltr'" [ngClass]="{'rtl': isAr()}">
          
          <!-- Banner: ID and status -->
          <div class="bg-blue-50/50 dark:bg-blue-950/20 border border-blue-100 dark:border-blue-900/50 rounded-2xl p-5 grid grid-cols-1 md:grid-cols-[minmax(0,1fr)_auto] items-center gap-4 md:gap-8">
            <div class="flex flex-wrap items-center gap-3 md:gap-5">
              <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] flex items-center justify-center flex-shrink-0">
                <i class="pi pi-file-edit text-base"></i>
              </div>
              <div class="flex flex-col text-start">
                <span class="text-[10px] font-black text-slate-400 uppercase tracking-widest">{{ 'suivi_branchement.ref_demande' | translate }}</span>
                <span class="text-base font-black text-slate-800 dark:text-white">
                  @if (selectedDemande().draftNumber) {
                    <bdi>{{ selectedDemande().draftNumber }}</bdi>
                  } @else {
                    {{ isAr() ? 'في انتظار المرفقات' : 'En attente de pièces jointes' }}
                  }
                </span>
              </div>
              @if (selectedDemande().numeroPrestationSic && selectedDemande().numeroPrestationSic !== 'null' && selectedDemande().numeroPrestationSic !== 'undefined' && selectedDemande().numeroPrestationSic.trim() !== '') {
                <div class="w-[1px] h-8 bg-blue-200 dark:bg-blue-800 mx-1 hidden sm:block"></div>
                <div class="flex flex-col text-start">
                  <span class="text-[10px] font-black text-slate-400 uppercase tracking-widest">{{ 'suivi_branchement.numero_prestation_sic' | translate }}</span>
                  <span class="text-base font-black text-slate-800 dark:text-white">
                    <bdi>{{ selectedDemande().numeroPrestationSic }}</bdi>
                  </span>
                </div>
              }
            </div>

            <app-branchement-status-summary 
              [etat]="selectedDemande().etat" 
              [statutDocuments]="selectedDemande().statutDocuments"
              [documents]="selectedDemande().piecesJointes"
              [statutPaiement]="selectedDemande().statutPaiement"
              [statutVoirie]="selectedDemande().statutVoirie"
              [variant]="'citizen'"
              [styleClass]="'flex flex-col items-start md:items-end justify-center gap-1.5 md:min-w-[260px] text-start md:text-end'">
            </app-branchement-status-summary>
          </div>

          <!-- Rejection Banner if rejected -->
          @if (selectedDemande().rawEtat === '4' && selectedDemande().motifRejet) {
            <div class="bg-red-50/50 dark:bg-red-950/20 border border-red-200 dark:border-red-900/50 rounded-2xl p-5 flex items-start gap-3 text-start">
              <i class="pi pi-times-circle text-red-500 mt-0.5 text-base"></i>
              <div class="flex flex-col">
                <span class="text-xs font-bold text-red-600 dark:text-red-400">{{ isAr() ? 'سبب الرفض' : 'Motif du rejet' }}</span>
                <span class="text-xs text-onas-text-body mt-1 font-semibold leading-relaxed">{{ selectedDemande().motifRejet }}</span>
              </div>
            </div>
          }

          <!-- Voirie Action Banner -->
          @if (selectedDemande().statutVoirie === 'REQUISE' || selectedDemande().statutVoirie === 'REFUSEE') {
            <div id="voirie-section" class="rounded-2xl p-5 flex flex-col md:flex-row items-start md:items-center justify-between gap-4 border transition-all"
                 [ngClass]="selectedDemande().statutVoirie === 'REFUSEE' 
                    ? 'bg-rose-50/70 dark:bg-rose-950/20 border-rose-300 dark:border-rose-900/60' 
                    : 'bg-amber-50/70 dark:bg-amber-950/20 border-amber-300 dark:border-amber-900/60'">
              <div class="flex items-start gap-3.5 text-start">
                <div class="w-10 h-10 rounded-xl flex items-center justify-center flex-shrink-0 mt-0.5"
                     [ngClass]="selectedDemande().statutVoirie === 'REFUSEE' ? 'bg-rose-100 dark:bg-rose-900/40 text-rose-600' : 'bg-amber-100 dark:bg-amber-900/40 text-amber-600'">
                  <i class="pi" [ngClass]="selectedDemande().statutVoirie === 'REFUSEE' ? 'pi-times-circle text-lg' : 'pi-exclamation-circle text-lg'"></i>
                </div>
                <div class="flex flex-col gap-1 text-start">
                  <div class="flex items-center gap-2">
                    <span class="text-xs font-bold uppercase tracking-wider"
                          [ngClass]="selectedDemande().statutVoirie === 'REFUSEE' ? 'text-rose-600 dark:text-rose-400' : 'text-amber-600 dark:text-amber-400'">
                      {{ selectedDemande().statutVoirie === 'REFUSEE' ? ('suivi_branchement.voirie_refusee_title' | translate) : ('suivi_branchement.voirie_requise_title' | translate) }}
                    </span>
                    <span class="inline-flex items-center px-2 py-0.5 rounded text-[10px] font-bold uppercase"
                          [ngClass]="selectedDemande().statutVoirie === 'REFUSEE' ? 'bg-rose-200/60 text-rose-800 dark:bg-rose-900/60 dark:text-rose-200' : 'bg-amber-200/60 text-amber-800 dark:bg-amber-900/60 dark:text-amber-200'">
                      {{ 'suivi_branchement.action_requise' | translate }}
                    </span>
                  </div>
                  <div class="text-xs text-onas-text-body font-medium leading-relaxed max-w-2xl mt-0.5">
                    @if (selectedDemande().statutVoirie === 'REFUSEE') {
                      <span>
                        {{ isAr() ? 'تم رفض ترخيص إشغال الطريق الخاص بكم من قبل الإدارة. ' : "Votre autorisation de voirie a été refusée par l'administration. " }}
                        @if (selectedDemande().motifRejetVoirie) {
                          <span class="font-bold text-rose-700 dark:text-rose-300">
                            ({{ isAr() ? 'السبب: ' : 'Motif : ' }}{{ selectedDemande().motifRejetVoirie }})
                          </span>
                        }
                        {{ isAr() ? 'يرجى تنزيل النموذج المعتمد وإعادة إيداع وثيقة جديدة ومطابقة.' : 'Veuillez télécharger le modèle officiel et déposer un document conforme.' }}
                      </span>
                    } @else {
                      <span>{{ 'suivi_branchement.voirie_requise_desc' | translate }}</span>
                    }
                  </div>
                </div>
              </div>

              <!-- Action buttons -->
              <div class="flex flex-wrap items-center gap-2 self-stretch md:self-center justify-end">
                <button 
                  pButton 
                  icon="pi pi-download" 
                  [label]="'suivi_branchement.telecharger_modele_voirie' | translate" 
                  [loading]="downloadingVoirieTemplate()"
                  class="p-button-outlined p-button-sm rounded-xl font-bold"
                  (click)="onDownloadVoirieTemplate()">
                </button>
                <input 
                  type="file" 
                  id="file_input_DEMANDE_VOIRIE_banner" 
                  class="hidden" 
                  accept=".pdf,.png,.jpg,.jpeg"
                  (change)="onUploadComplementaryFile($event, 'DEMANDE_VOIRIE')" 
                />
                <button 
                  pButton 
                  icon="pi pi-upload" 
                  [label]="'suivi_branchement.deposer_voirie' | translate" 
                  [loading]="uploadingDocCode === 'DEMANDE_VOIRIE'"
                  class="p-button-primary p-button-sm rounded-xl font-bold"
                  (click)="triggerFileInput('file_input_DEMANDE_VOIRIE_banner')">
                </button>
              </div>
            </div>
          }

          <!-- Information Grid -->
          <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
            
            <!-- Type de demande -->
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-tag text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.type_demande' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.nature_raccordement' | translate }}</span>
                </div>
              </div>
              <div class="flex flex-col gap-2.5 text-xs text-start">
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'suivi_branchement.nature' | translate }}</span>
                  <span class="font-bold text-[#09549e]">{{ getNatureLabel(selectedDemande().nature) }}</span>
                </div>
                
                @if (selectedDemande().nature !== 'LOTISSEMENT') {
                  <div class="flex flex-col gap-0.5">
                    <span class="text-onas-text-muted">{{ 'branchement.sonede_option.label' | translate }}</span>
                    <span class="font-bold text-onas-text-title">
                      {{ selectedDemande().optionSonede === 'EXISTANT' ? ('branchement.sonede_option.existant' | translate) : ('branchement.sonede_option.pas_de_branchement' | translate) }}
                    </span>
                  </div>
                  @if (selectedDemande().optionSonede === 'EXISTANT') {
                    <div class="flex flex-col gap-0.5">
                      <span class="text-onas-text-muted">{{ 'suivi_branchement.ref_contrat' | translate }}</span>
                      <span class="font-bold text-onas-text-title"><bdi>{{ selectedDemande().referenceSonede }}</bdi></span>
                    </div>
                  }
                } @else {
                  <div class="flex flex-col gap-0.5">
                    <span class="text-onas-text-muted">{{ 'branchement.adresse.ref_lot' | translate }}</span>
                    <span class="font-bold text-onas-text-title">{{ selectedDemande().referenceLotissement }}</span>
                  </div>
                  <div class="flex flex-col gap-0.5">
                    <span class="text-onas-text-muted">{{ 'branchement.adresse.nb_lots' | translate }}</span>
                    <span class="font-bold text-onas-text-title">{{ selectedDemande().nombreLots }}</span>
                  </div>
                }
              </div>
            </div>

            <!-- Demandeur -->
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-user text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.demandeur' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.coords_client' | translate }}</span>
                </div>
              </div>
              <div class="grid grid-cols-2 gap-3 text-xs text-start">
                @if ((selectedDemande().optionSonede === 'EXISTANT' || selectedDemande().referenceSonede || selectedDemande().contrat || selectedDemande().proprietaire) && selectedDemande().proprietaire) {
                  <div class="flex flex-col gap-0.5 col-span-2">
                    <span class="text-onas-text-muted">{{ 'branchement.client.sonede_owner' | translate }}</span>
                    <span class="font-bold text-onas-text-title">{{ selectedDemande().proprietaire }}</span>
                  </div>
                }
                <div class="flex flex-col gap-0.5 col-span-2 sm:col-span-1">
                  <span class="text-onas-text-muted">{{ 'branchement.client.applicant_full_name' | translate }}</span>
                  <span class="font-bold text-onas-text-title">{{ selectedDemande().demandeur || (selectedDemande().prenom + ' ' + selectedDemande().nom) }}</span>
                </div>
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.client.cin' | translate }}</span>
                  <span class="font-bold text-onas-text-title"><bdi>{{ selectedDemande().cin }}</bdi></span>
                </div>
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.client.phone' | translate }}</span>
                  <span class="font-bold text-onas-text-title"><bdi>{{ selectedDemande().telephone }}</bdi></span>
                </div>
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.client.email' | translate }}</span>
                  <span class="font-bold text-onas-text-title truncate" [title]="selectedDemande().email"><bdi>{{ selectedDemande().email }}</bdi></span>
                </div>
              </div>
            </div>

            <!-- Localisation -->
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-map-marker text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.localisation' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.adresse_raccordement' | translate }}</span>
                </div>
              </div>
              <div class="flex flex-col gap-2.5 text-xs text-start">
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.adresse.label' | translate }}</span>
                  <span class="font-bold text-onas-text-title">{{ selectedDemande().adresse }}</span>
                </div>
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.adresse.zip' | translate }}</span>
                  <span class="font-bold text-onas-text-title">{{ selectedDemande().codePostal }}</span>
                </div>
              </div>
            </div>

            <!-- Travaux / Catégorie -->
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-cog text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.travaux' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.params_categorie' | translate }}</span>
                </div>
              </div>
              <div class="flex flex-col gap-2.5 text-xs text-start">
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.works.cat' | translate }}</span>
                  <span class="font-bold text-onas-text-title">{{ getCategorieLabel(selectedDemande().categorie) }}</span>
                </div>
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.works.exec' | translate }}</span>
                  <span class="font-bold text-onas-text-title">
                    {{ selectedDemande().execution === 'ONAS' ? ('branchement.works.exec_onas' | translate) : ('branchement.works.exec_client' | translate) }}
                  </span>
                </div>
              </div>
            </div>

          </div>

          <!-- Documents Section -->
          @if (documentsFournis && documentsFournis.length > 0) {
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-paperclip text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.pieces_jointes' | translate }} ({{ 'common.initial' | translate }})</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.docs_fournis' | translate }}</span>
                </div>
              </div>
              <div class="flex flex-col gap-3">
                @for (doc of documentsFournis; track doc.code) {
                  <div class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/20 gap-4 text-xs">
                    <div class="flex items-start gap-3 text-start">
                      <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center flex-shrink-0 mt-0.5">
                        <i class="pi" [ngClass]="getFileIconClass(doc.mimeType)"></i>
                      </div>
                      <div class="flex flex-col gap-1 text-start">
                        <span class="font-bold text-sm text-onas-text-title text-start">
                          {{ isAr() ? (doc.libelleAr || doc.libelle) : doc.libelle }}
                        </span>
                        
                        @if (doc.uploaded) {
                          <div class="flex flex-wrap items-center gap-x-2 gap-y-1 text-onas-text-muted mt-0.5 text-start">
                            <span class="font-medium text-onas-ui-text-accent truncate max-w-[200px]">{{ doc.name }}</span>
                            <span class="text-slate-300 dark:text-zinc-700">|</span>
                            <span>{{ doc.mimeType || (isAr() ? 'نوع غير معروف' : 'Type inconnu') }}</span>
                            <span class="text-slate-300 dark:text-zinc-700">|</span>
                            <span>{{ formatBytes(doc.size) }}</span>
                            @if (doc.dateCreation) {
                              <span class="text-slate-300 dark:text-zinc-700">|</span>
                              <span>{{ isAr() ? ('تم إيداعه في ' + doc.dateCreation) : ('Déposé le ' + doc.dateCreation) }}</span>
                            }
                          </div>
                          <div class="mt-1 text-start">
                            <span class="inline-flex items-center gap-1 text-[10px] text-emerald-500 font-bold uppercase tracking-wider">
                              <i class="pi pi-check-circle"></i> {{ isAr() ? 'مقدم' : 'Déposé' }}
                            </span>
                          </div>
                        } @else {
                          <div class="text-start">
                            <span class="inline-flex items-center gap-1 text-[10px] text-amber-500 font-bold uppercase tracking-wider mt-1">
                              <i class="pi pi-exclamation-triangle"></i> {{ isAr() ? 'غير مقدم' : 'Non déposé' }}
                            </span>
                          </div>
                        }
                      </div>
                    </div>
                    
                    @if (doc.uploaded) {
                      <div class="flex items-center gap-2 self-end md:self-center">
                        <button 
                          pButton 
                          icon="pi pi-eye" 
                          [label]="isAr() ? 'معاينة' : 'Consulter'" 
                          class="p-button-outlined p-button-sm rounded-xl font-bold"
                          (click)="previewDocument(selectedDemande().id, doc)">
                        </button>
                        <button 
                          pButton 
                          icon="pi pi-download" 
                          [label]="isAr() ? 'تحميل' : 'Télécharger'" 
                          class="p-button-primary p-button-sm rounded-xl font-bold"
                          (click)="downloadDocument(selectedDemande().id, doc)">
                        </button>
                      </div>
                    }
                  </div>
                }
              </div>
            </div>
          }

          <!-- Documents after survey -->
          @if (piecesJointesAfterSurvey && piecesJointesAfterSurvey.length > 0) {
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-map text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.constat_dossier' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.docs_constat' | translate }}</span>
                </div>
              </div>
              <div class="flex flex-col gap-3">
                @for (doc of piecesJointesAfterSurvey; track doc.code) {
                  <div class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/20 gap-4 text-xs">
                    <div class="flex items-start gap-3 text-start">
                      <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center flex-shrink-0 mt-0.5">
                        <i class="pi" [ngClass]="getFileIconClass(doc.mimeType)"></i>
                      </div>
                      <div class="flex flex-col gap-1 text-start">
                        <span class="font-bold text-sm text-onas-text-title text-start">
                          {{ isAr() ? (doc.libelleAr || doc.libelle) : doc.libelle }}
                        </span>
                        @if (doc.uploaded) {
                          <div class="flex flex-wrap items-center gap-x-2 gap-y-1 text-onas-text-muted mt-0.5 text-start">
                            <span class="font-medium text-onas-ui-text-accent truncate max-w-[200px]">{{ doc.name }}</span>
                            <span class="text-slate-300 dark:text-zinc-700">|</span>
                            <span>{{ formatBytes(doc.size) }}</span>
                          </div>
                          <div class="mt-1 text-start">
                            <span class="inline-flex items-center gap-1 text-[10px] text-emerald-500 font-bold uppercase tracking-wider">
                              <i class="pi pi-check-circle"></i> {{ isAr() ? 'مقدم' : 'Déposé' }}
                            </span>
                          </div>
                        } @else {
                          <div class="mt-1 text-start">
                            @if (isAfterSurveyStageActive) {
                              <span class="inline-flex items-center gap-1 text-[10px] text-amber-500 font-bold uppercase tracking-wider">
                                <i class="pi pi-exclamation-triangle"></i> {{ isAr() ? 'ناقص' : 'Manquant' }}
                              </span>
                            } @else {
                              <span class="inline-flex items-center gap-1 text-[10px] text-slate-400 dark:text-slate-500 font-bold uppercase tracking-wider">
                                <i class="pi pi-clock"></i> {{ isAr() ? 'مطلوب في مرحلة لاحقة' : 'Requis ultérieurement' }}
                              </span>
                            }
                          </div>
                        }
                      </div>
                    </div>
                    <div class="flex items-center gap-2 self-end md:self-center">
                      @if (doc.uploaded) {
                        <button 
                          pButton 
                          icon="pi pi-eye" 
                          [label]="isAr() ? 'معاينة' : 'Consulter'" 
                          class="p-button-outlined p-button-sm rounded-xl font-bold"
                          (click)="previewDocument(selectedDemande().id, doc)">
                        </button>
                        <button 
                          pButton 
                          icon="pi pi-download" 
                          [label]="isAr() ? 'تحميل' : 'Télécharger'" 
                          class="p-button-primary p-button-sm rounded-xl font-bold"
                          (click)="downloadDocument(selectedDemande().id, doc)">
                        </button>
                        @if (isAfterSurveyStageActive) {
                          <button 
                            pButton 
                            icon="pi pi-trash" 
                            class="p-button-danger p-button-outlined p-button-sm rounded-xl font-bold"
                            [loading]="deletingDocCode === doc.code"
                            (click)="onDeleteComplementaryFile(doc.code, doc.stage)">
                          </button>
                        }
                      } @else if (isAfterSurveyStageActive) {
                        <input type="file" [id]="'file_' + doc.code" class="hidden" (change)="onUploadComplementaryFile($event, doc.code)" />
                        <button 
                          pButton 
                          icon="pi pi-upload" 
                          [label]="isAr() ? 'تحميل' : 'Déposer'" 
                          class="p-button-outlined p-button-sm rounded-xl font-bold"
                          [loading]="uploadingDocCode === doc.code"
                          (click)="triggerFileInput('file_' + doc.code)">
                        </button>
                      }
                    </div>
                  </div>
                }
              </div>
            </div>
          }

          <!-- Complementary Documents Section -->
          @if (selectedDemande().rawEtat === '5' || (piecesJointesComplementaires && piecesJointesComplementaires.length > 0)) {
            <div id="complement-section" class="bg-onas-bg-card rounded-2xl border border-amber-200 dark:border-amber-900 bg-amber-50/10 dark:bg-amber-950/5 p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-amber-200 dark:border-amber-900 pb-3">
                <div class="w-9 h-9 rounded-xl bg-amber-100 dark:bg-amber-950/30 text-amber-600 flex items-center justify-center">
                  <i class="pi pi-exclamation-circle text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-amber-600 dark:text-amber-400 uppercase tracking-widest">{{ 'suivi_branchement.complement_requis' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.docs_complementaires' | translate }}</span>
                </div>
              </div>

              <!-- Admin Instructions/Comment -->
              <div class="p-4 bg-white dark:bg-zinc-900 rounded-xl border border-amber-200 dark:border-amber-800 text-xs text-onas-text-body text-start">
                <strong>{{ 'suivi_branchement.instructions_admin' | translate }}</strong>
                <p class="mt-1 leading-relaxed whitespace-pre-line text-onas-text-muted">
                  {{ selectedDemande().commentaireComplement || ('suivi_branchement.no_admin_instructions' | translate) }}
                </p>
              </div>

              <!-- Title for requested documents list -->
              <div class="text-xs font-bold text-onas-text-title text-start uppercase tracking-wider mt-2 border-l-4 border-amber-500 pl-2">
                {{ 'suivi_branchement.requested_documents' | translate }}
              </div>

              <div class="flex flex-col gap-3">
                @for (doc of piecesJointesComplementaires; track doc.code) {
                  <div class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-onas-border-subtle bg-white dark:bg-zinc-900 gap-4 text-xs">
                    <div class="flex items-start gap-3 text-start">
                      <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center flex-shrink-0 mt-0.5">
                        <i class="pi" [ngClass]="getFileIconClass(doc.mimeType)"></i>
                      </div>
                      <div class="flex flex-col gap-1 text-start">
                        <span class="font-bold text-sm text-onas-text-title">
                          {{ isAr() ? (doc.libelleAr || doc.libelle) : doc.libelle }}
                          @if (doc.required) {
                            <span class="text-red-500">*</span>
                          }
                        </span>
                        
                        @if (doc.uploaded) {
                          <div class="flex flex-wrap items-center gap-x-2 gap-y-1 text-onas-text-muted mt-0.5">
                            <span class="font-medium text-onas-ui-text-accent truncate max-w-[200px]">{{ doc.name }}</span>
                            <span class="text-slate-300 dark:text-zinc-700">|</span>
                            <span>{{ formatBytes(doc.size) }}</span>
                          </div>
                          <div class="mt-1">
                            <span class="inline-flex items-center gap-1 text-[10px] text-emerald-500 font-bold uppercase tracking-wider">
                              <i class="pi pi-check-circle"></i> {{ isAr() ? 'مقدم' : 'Déposé' }}
                            </span>
                          </div>
                        } @else {
                          <div>
                            <span class="inline-flex items-center gap-1 text-[10px] text-amber-500 font-bold uppercase tracking-wider mt-1">
                              <i class="pi pi-clock"></i> {{ 'suivi_branchement.pending_upload' | translate }}
                            </span>
                            <span class="inline-flex items-center gap-1 text-[10px] text-slate-500 font-bold uppercase tracking-wider mx-2">
                              {{ doc.required ? ('suivi_branchement.required' | translate) : (isAr() ? 'اختياري' : 'Facultatif') }}
                            </span>
                          </div>
                        }
                      </div>
                    </div>
                    
                    <!-- Actions for Complementary Documents -->
                    <div class="flex items-center gap-2 self-end md:self-center">
                      @if (doc.uploaded) {
                        <button 
                          pButton 
                          icon="pi pi-eye" 
                          [label]="isAr() ? 'معاينة' : 'Consulter'" 
                          class="p-button-outlined p-button-sm rounded-xl font-bold"
                          (click)="previewDocument(selectedDemande().id, doc)">
                        </button>
                        @if (selectedDemande().rawEtat === '5') {
                          <input 
                            type="file" 
                            [id]="'file_replace_input_' + doc.code" 
                            class="hidden" 
                            accept=".pdf,.png,.jpg,.jpeg"
                            (change)="onUploadComplementaryFile($event, doc.code)" 
                          />
                          <button 
                            pButton 
                            icon="pi pi-refresh" 
                            [label]="'suivi_branchement.replace_file' | translate" 
                            [disabled]="uploadingDocCode === doc.code"
                            class="p-button-outlined p-button-sm rounded-xl font-bold"
                            (click)="triggerFileInput('file_replace_input_' + doc.code)">
                          </button>
                          <button 
                            pButton 
                            icon="pi pi-trash" 
                            [label]="'suivi_branchement.remove_file' | translate" 
                            severity="danger"
                            [disabled]="deletingDocCode === doc.code"
                            class="p-button-text p-button-sm rounded-xl font-bold"
                            (click)="onDeleteComplementaryFile(doc.code, doc.stage)">
                          </button>
                        }
                      } @else {
                        @if (selectedDemande().rawEtat === '5') {
                          <input 
                            type="file" 
                            [id]="'file_input_' + doc.code" 
                            class="hidden" 
                            accept=".pdf,.png,.jpg,.jpeg"
                            (change)="onUploadComplementaryFile($event, doc.code)" 
                          />
                          <button 
                            pButton 
                            [icon]="uploadingDocCode === doc.code ? 'pi pi-spin pi-spinner' : 'pi pi-upload'" 
                            [label]="'suivi_branchement.choose_file' | translate" 
                            [disabled]="uploadingDocCode === doc.code"
                            class="p-button-primary p-button-sm rounded-xl font-bold"
                            (click)="triggerFileInput('file_input_' + doc.code)">
                          </button>
                        }
                      }
                    </div>
                  </div>
                }
              </div>
            </div>
          }

          <!-- History Log -->
          @if (selectedDemande().historique && selectedDemande().historique.length > 0) {
            <div class="bg-onas-bg-card rounded-2xl border border-onas-border-card p-6 flex flex-col gap-4">
              <div class="flex items-center gap-3 border-b border-onas-border-subtle/50 pb-3">
                <div class="w-9 h-9 rounded-xl bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center">
                  <i class="pi pi-history text-sm"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-bold text-[10px] text-onas-text-muted uppercase tracking-widest">{{ 'suivi_branchement.historique_dossier' | translate }}</span>
                  <span class="text-sm font-bold text-onas-text-title">{{ 'suivi_branchement.suivi_etapes' | translate }}</span>
                </div>
              </div>
              <div class="flex flex-col gap-4 py-2 text-xs relative text-start border-slate-200 dark:border-zinc-800"
                   [ngClass]="isAr() ? 'pr-4 border-r mr-3' : 'pl-4 border-l ml-3'">
                @for (event of selectedDemande().historique; track event.dateAction) {
                  <div class="relative" [ngClass]="isAr() ? 'pr-6' : 'pl-6'">
                    <span class="absolute top-1.5 w-2.5 h-2.5 rounded-full ring-4 ring-slate-100 dark:ring-zinc-800 bg-slate-400"
                          [ngClass]="isAr() ? 'right-0 translate-x-[21px]' : 'left-0 -translate-x-[21px]'"></span>
                    <span class="text-onas-text-muted font-semibold block">
                      <span dir="ltr" class="inline-block">{{ event.dateAction | date: 'dd/MM/yyyy HH:mm' }}</span>
                    </span>
                    <span class="font-bold text-onas-text-title block">
                      {{ getHistoryEventTitle(event) }}
                    </span>
                    @if (getHistoryCommentData(event); as c) {
                      <div class="text-[10px] block mt-1 p-2 bg-slate-50 dark:bg-zinc-800/30 rounded-lg border border-onas-border-subtle/30 leading-relaxed text-onas-text-muted">
                        @switch (c.type) {
                          @case ('creation') {
                            <span>{{ isAr() ? 'إيداع الطلب الأولي بنجاح عبر البوابة الرقمية.' : 'Soumission initiale de la demande via le portail.' }}</span>
                          }
                          @case ('validation') {
                            @if (c.prestationNumber) {
                              @if (isAr()) {
                                <span>تعيين رقم المعاملة لدى الديوان (SIC): <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.prestationNumber }}</bdi></span>
                              } @else {
                                <span>Attribution du numéro de prestation SIC : <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.prestationNumber }}</bdi></span>
                              }
                            } @else {
                              <span>{{ isAr() ? 'تمت المصادقة بنجاح على طلب الربط.' : 'Demande de branchement validée avec succès.' }}</span>
                            }
                          }
                          @case ('complement') {
                            <div class="flex flex-col gap-1">
                              @if (c.requestedDocs) {
                                <div>
                                  <span>{{ isAr() ? 'طلب وثائق تكميلية: ' : 'Documents demandés : ' }}</span>
                                  <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.requestedDocs }}</bdi>
                                </div>
                              }
                              @if (c.adminNote) {
                                <div>
                                  <span class="font-semibold">{{ isAr() ? 'ملاحظة: ' : 'Commentaire : ' }}</span>
                                  <span>{{ c.adminNote }}</span>
                                </div>
                              }
                            </div>
                          }
                          @case ('complement_submitted') {
                            <span>{{ isAr() ? 'قام المواطن بتقديم الوثائق التكميلية المطلوبة.' : 'Le citoyen a transmis les documents complémentaires demandés.' }}</span>
                          }
                          @case ('sic_correction') {
                            <span>{{ isAr() ? 'تم تصحيح رقم معاملة التطهير (SIC).' : 'Le numéro de prestation SIC a été corrigé.' }}</span>
                          }
                          @case ('payment_initiated') {
                            @if (isAr()) {
                              <span>تم بدء عملية الدفع الإلكتروني من قبل المواطن عبر <bdi class="font-bold text-slate-700 dark:text-zinc-200">ClickToPay</bdi>. التوجيه نحو منصة الدفع الآمنة.</span>
                            } @else {
                              <span>Paiement en ligne initié par le citoyen via <bdi class="font-bold text-slate-700 dark:text-zinc-200">ClickToPay</bdi>. Redirection vers la passerelle sécurisée.</span>
                            }
                          }
                          @case ('payment_completed') {
                            @if (isAr()) {
                              <span>
                                تمت المصادقة على المعالجة الإدارية لدى (SIC)
                                @if (c.operator) {
                                  من قبل العون <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.operator }}</bdi>
                                }
                                لخلاص عرض السعر
                                @if (c.paymentMode || c.paymentAmount) {
                                  (
                                  @if (c.paymentMode) {
                                    <span>طريقة الدفع: <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.paymentMode }}</bdi></span>
                                  }
                                  @if (c.paymentMode && c.paymentAmount) {
                                    <span>، </span>
                                  }
                                  @if (c.paymentAmount) {
                                    <span>المبلغ: <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.paymentAmount }}</bdi></span>
                                  }
                                  )
                                }
                                .
                              </span>
                            } @else {
                              <span>
                                Traitement administratif SIC validé
                                @if (c.operator) {
                                  par l'agent <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.operator }}</bdi>
                                }
                                pour le paiement de devis
                                @if (c.paymentMode || c.paymentAmount) {
                                  (
                                  @if (c.paymentMode) {
                                    <span>Mode : <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.paymentMode }}</bdi></span>
                                  }
                                  @if (c.paymentMode && c.paymentAmount) {
                                    <span>, </span>
                                  }
                                  @if (c.paymentAmount) {
                                    <span>Montant : <bdi class="font-bold text-slate-700 dark:text-zinc-200">{{ c.paymentAmount }}</bdi></span>
                                  }
                                  )
                                }
                                .
                              </span>
                            }
                          }
                          @case ('payment_proof') {
                            <span>{{ isAr() ? 'تم تقديم وصل الدفع وهو قيد التحقق من قبل مصالح الديوان.' : 'Justificatif de paiement transmis. En attente de vérification par les services de l\'ONAS.' }}</span>
                          }
                          @case ('payment_facility') {
                            <span>{{ isAr() ? 'تمت المصادقة على طلب التسهيلات في الدفع من قبل مصالح الديوان.' : 'Facilité de paiement validée par les services de l\'ONAS.' }}</span>
                          }
                          @case ('rejet') {
                            <div class="flex flex-col gap-1">
                              <span>{{ isAr() ? 'تم رفض طلب الربط.' : 'Demande de branchement rejetée.' }}</span>
                              @if (c.adminNote) {
                                <div>
                                  <span class="font-semibold">{{ isAr() ? 'السبب: ' : 'Motif : ' }}</span>
                                  <span>{{ c.adminNote }}</span>
                                </div>
                              }
                            </div>
                          }
                          @case ('voirie_requested') {
                            <span>{{ isAr() ? 'طلب ترخيص إشغال الطريق من قبل الإدارة.' : "Autorisation de voirie requise par l'administration." }}</span>
                          }
                          @case ('voirie_uploaded') {
                            <span>{{ isAr() ? 'قام المواطن بإيداع ترخيص إشغال الطريق بنجاح.' : "Le citoyen a déposé l'autorisation de voirie." }}</span>
                          }
                          @case ('voirie_validated') {
                            <span>{{ isAr() ? 'تمت المصادقة على ترخيص إشغال الطريق من قبل الإدارة.' : "Autorisation de voirie validée avec succès par l'administration." }}</span>
                          }
                          @case ('voirie_rejected') {
                            <div class="flex flex-col gap-1">
                              <span>{{ isAr() ? 'تم رفض ترخيص إشغال الطريق.' : "Autorisation de voirie refusée par l'administration." }}</span>
                              @if (c.adminNote) {
                                <div>
                                  <span class="font-semibold">{{ isAr() ? 'السبب: ' : 'Motif : ' }}</span>
                                  <span>{{ c.adminNote }}</span>
                                </div>
                              }
                            </div>
                          }
                          @default {
                            <span>{{ c.text }}</span>
                          }
                        }
                      </div>
                    }
                  </div>
                }
              </div>
            </div>
          }

          <!-- Section Paiement du devis -->
          @if (selectedDemande().quoteAvailable) {
            <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-100 dark:border-zinc-800 p-6 flex flex-col gap-6 shadow-sm animate-fadein">
              <div class="flex items-center gap-3 border-b border-slate-100 dark:border-zinc-800 pb-4">
                <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] flex items-center justify-center flex-shrink-0">
                  <i class="pi pi-credit-card text-base"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="font-black text-[10px] text-slate-400 dark:text-zinc-500 uppercase tracking-widest">{{ 'suivi_branchement.paiement_devis_title' | translate }}</span>
                  <span class="text-sm font-black text-slate-800 dark:text-white">{{ 'suivi_branchement.paiement_devis_subtitle' | translate }}</span>
                </div>
              </div>

              <!-- Cas A : Devis disponible et non payé (Etat 3, status AVAILABLE) -->
              @if (selectedDemande().paymentStatus === 'AVAILABLE' && selectedDemande().rawEtat === '3') {
                <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-start">
                  <p class="text-xs text-slate-600 dark:text-zinc-400 font-medium max-w-xl leading-relaxed">
                    {{ 'suivi_branchement.devis_disponible_msg' | translate }}
                  </p>
                  <div class="flex flex-wrap sm:flex-nowrap gap-3 w-full sm:w-auto">
                    <button 
                      pButton 
                      type="button" 
                      [label]="'suivi_branchement.consulter_devis' | translate" 
                      icon="pi pi-eye" 
                      class="p-button-outlined p-button-secondary rounded-xl font-bold text-xs py-3 px-5 flex-1 sm:flex-initial"
                      (click)="viewQuoteDocument(selectedDemande())">
                    </button>
                    <button 
                      pButton 
                      type="button" 
                      [label]="'suivi_branchement.payer_devis' | translate" 
                      icon="pi pi-credit-card" 
                      class="p-button-primary bg-[#09549e] hover:bg-[#084887] border-0 rounded-xl font-bold text-xs py-3 px-5 flex-1 sm:flex-initial"
                      (click)="navigateToPayment(selectedDemande().id)">
                    </button>
                  </div>
                </div>
              }

              <!-- Cas B : Paiement en cours (Etat 6, status PENDING) -->
              @else if (selectedDemande().rawEtat === '6' || selectedDemande().paymentStatus === 'PENDING') {
                <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-start">
                  <p class="text-xs text-slate-600 dark:text-zinc-400 font-medium flex items-center gap-2 leading-relaxed">
                    <i class="pi pi-spin pi-spinner text-amber-500"></i>
                    {{ 'suivi_branchement.paiement_en_cours_msg' | translate }}
                  </p>
                  <div class="flex flex-wrap sm:flex-nowrap gap-3 w-full sm:w-auto">
                    <button 
                      pButton 
                      type="button" 
                      [label]="'suivi_branchement.consulter_devis' | translate" 
                      icon="pi pi-eye" 
                      class="p-button-outlined p-button-secondary rounded-xl font-bold text-xs py-3 px-5 flex-1 sm:flex-initial"
                      (click)="viewQuoteDocument(selectedDemande())">
                    </button>
                    <button 
                      pButton 
                      type="button" 
                      [label]="'suivi_branchement.reprendre_paiement' | translate" 
                      icon="pi pi-replay" 
                      class="p-button-warning rounded-xl font-bold text-xs py-3 px-5 flex-1 sm:flex-initial"
                      (click)="navigateToPayment(selectedDemande().id)">
                    </button>
                  </div>
                </div>
              }

              <!-- Cas C : Justificatif en attente (Etat 7, status AWAITING_PROOF_VALIDATION) -->
              @else if (selectedDemande().rawEtat === '7' || selectedDemande().paymentStatus === 'AWAITING_PROOF_VALIDATION') {
                <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-start">
                  <p class="text-xs text-[#09549e] font-semibold flex items-center gap-2 leading-relaxed">
                    <i class="pi pi-clock"></i>
                    {{ 'suivi_branchement.justificatif_attente_msg' | translate }}
                  </p>
                  <div class="flex gap-3 w-full sm:w-auto">
                    <button 
                      pButton 
                      type="button" 
                      [label]="'suivi_branchement.consulter_devis' | translate" 
                      icon="pi pi-eye" 
                      class="p-button-outlined p-button-secondary rounded-xl font-bold text-xs py-3 px-5 w-full sm:w-auto"
                      (click)="viewQuoteDocument(selectedDemande())">
                    </button>
                  </div>
                </div>
              }

              <!-- Cas D : Paiement effectué (Etat 10 or PAID) -->
              @else if (selectedDemande().rawEtat === '10' || selectedDemande().paymentStatus === 'PAID') {
                <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-start">
                  <p class="text-xs text-emerald-600 dark:text-emerald-400 font-bold flex items-center gap-2 leading-relaxed">
                    <i class="pi pi-check-circle"></i>
                    {{ 'suivi_branchement.paiement_confirme_msg' | translate }}
                  </p>
                  <div class="flex gap-3 w-full sm:w-auto">
                    <button 
                      pButton 
                      type="button" 
                      [label]="'suivi_branchement.consulter_devis' | translate" 
                      icon="pi pi-eye" 
                      class="p-button-outlined p-button-secondary rounded-xl font-bold text-xs py-3 px-5 w-full sm:w-auto"
                      (click)="viewQuoteDocument(selectedDemande())">
                    </button>
                  </div>
                </div>
              }

              <!-- Cas E : Devis expiré (Etat 12 or EXPIRED) -->
              @else if (selectedDemande().rawEtat === '12' || selectedDemande().quoteExpired || selectedDemande().paymentStatus === 'EXPIRED') {
                <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-start">
                  <p class="text-xs text-rose-600 dark:text-rose-400 font-bold flex items-center gap-2 leading-relaxed">
                    <i class="pi pi-exclamation-triangle"></i>
                    {{ 'suivi_branchement.devis_expire_msg' | translate }}
                  </p>
                </div>
              }
            </div>
          }

          <!-- Action submit area for state 5 -->
          @if (selectedDemande().rawEtat === '5') {
            <div class="bg-slate-50 dark:bg-zinc-800/20 border border-onas-border-subtle rounded-2xl p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4 mt-2">
              <div class="flex items-start gap-3 text-start">
                <i class="pi pi-info-circle text-[#09549e] mt-0.5 text-base"></i>
                <div class="flex flex-col">
                  <span class="text-xs font-bold text-onas-text-title">{{ 'suivi_branchement.docs_complementaires' | translate }}</span>
                  <span class="text-[11px] text-onas-text-muted mt-0.5">
                    {{ 'suivi_branchement.all_required_files_needed' | translate }}
                  </span>
                </div>
              </div>
              <button 
                pButton 
                [icon]="submittingComplement() ? 'pi pi-spin pi-spinner' : 'pi pi-send'"
                [label]="'suivi_branchement.submit_complement' | translate" 
                [disabled]="!canSubmitComplement || submittingComplement()"
                class="p-button-warning rounded-xl font-bold py-3 px-6 text-xs w-full sm:w-auto"
                (click)="confirmSubmitComplement()">
              </button>
            </div>
          }

        </div>
      }
      <ng-template pTemplate="footer">
        <div class="flex justify-end gap-3 w-full">
          <button pButton [label]="'suivi_branchement.fermer' | translate" icon="pi pi-times" class="p-button-outlined rounded-xl font-bold" (click)="detailVisible = false"></button>
        </div>
      </ng-template>
    </p-dialog>

    <!-- Preview Dialog -->
    <p-dialog 
      [(visible)]="previewVisible" 
      [header]="(isAr() ? 'معاينة الوثيقة: ' : 'Aperçu du document : ') + previewName" 
      [modal]="true" 
      [style]="{ width: '90vw', maxWidth: '1000px', height: '90vh' }"
      [contentStyle]="{ height: 'calc(100% - 50px)', padding: '0' }"
      [draggable]="false"
      [resizable]="false"
      (onHide)="closePreview()"
      styleClass="rounded-2xl overflow-hidden shadow-2xl font-sans">
      
      @if (loadingPreview()) {
        <div class="flex justify-center items-center h-full bg-slate-50 dark:bg-zinc-950">
          <i class="pi pi-spin pi-spinner text-4xl text-[#09549e]"></i>
        </div>
      } @else {
        <div class="w-full h-full flex flex-col bg-slate-50 dark:bg-zinc-950 p-4" [dir]="isAr() ? 'rtl' : 'ltr'">
          @if (previewType === 'pdf' && previewUrl) {
            <iframe 
              [src]="previewUrl" 
              class="w-full h-full border-0 rounded-xl shadow-sm bg-white"
              [title]="isAr() ? 'معاينة PDF' : 'Aperçu PDF'">
            </iframe>
          } @else if (previewType === 'image' && previewUrl) {
            <div class="w-full h-full flex items-center justify-center overflow-auto p-4 bg-zinc-900/5 dark:bg-black/40 rounded-xl border border-dashed border-slate-200 dark:border-zinc-800">
              <img 
                [src]="previewUrl" 
                class="max-w-full max-h-full object-contain rounded-lg shadow-md"
                [alt]="isAr() ? 'معاينة الوثيقة' : 'Aperçu Document'" />
            </div>
          } @else {
            <div class="w-full h-full flex flex-col items-center justify-center gap-4 text-center p-8 bg-white dark:bg-zinc-900 rounded-xl shadow-sm border border-slate-200 dark:border-zinc-800">
              <div class="w-16 h-16 rounded-full bg-amber-50 dark:bg-amber-950/20 text-amber-500 flex items-center justify-center">
                <i class="pi pi-exclamation-triangle text-3xl"></i>
              </div>
              <div class="flex flex-col gap-1 max-w-md">
                <span class="text-base font-bold text-onas-text-title">{{ isAr() ? 'المعاينة غير متاحة' : 'Aperçu indisponible' }}</span>
                <span class="text-sm text-onas-text-muted">
                  {{ isAr() ? 'تنسيق هذا الملف لا يدعم المعاينة المباشرة. يرجى تحميله لمعاينته على جهازك.' : 'Le format de ce fichier ne supporte pas l\'aperçu en ligne. Veuillez le télécharger pour le consulter sur votre appareil.' }}
                </span>
              </div>
              <button 
                pButton 
                icon="pi pi-download" 
                [label]="isAr() ? 'تحميل الملف' : 'Télécharger le fichier'" 
                class="p-button-primary rounded-xl font-bold mt-2"
                (click)="downloadDirectlyFromPreview()">
              </button>
            </div>
          }
        </div>
      }
    </p-dialog>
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
    
    /* Custom Input styling to prevent PrimeNG directive overrides */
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
    
    /* LTR Logic: Left icon, left padding */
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
    
    /* RTL Logic: Right icon, right padding */
    :host-context([dir="rtl"]) .onas-search-input-wrapper i,
    :host-context(.rtl) .onas-search-input-wrapper i,
    .rtl .onas-search-input-wrapper i {
      right: 16px !important;
      left: auto !important;
    }
    
    :host-context([dir="rtl"]) .onas-search-input,
    :host-context(.rtl) .onas-search-input,
    .rtl .onas-search-input {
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

    /* Spacings and styles overrides for the PrimeNG Paginator container */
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
  `]
})
export class SuiviDemandesComponent implements OnInit {
  private service = inject(BranchementService);
  private fb = inject(FormBuilder);
  private translate = inject(TranslateService);
  private sanitizer = inject(DomSanitizer);
  private router = inject(Router);
  private route = inject(ActivatedRoute);
  private messageService = inject(MessageService);
  private confirmationService = inject(ConfirmationService);
  protected store = inject(BranchementStore);
  private paiementDevisService = inject(PaiementDevisService);

  normalizeDocumentStage(doc: PieceJointeMeta): string {
    if (doc.stage) {
      return doc.stage.trim().toUpperCase();
    }
    const code = (doc.code || '').toUpperCase();
    if (code === 'DEMANDE_VOIRIE' || code === 'BON_COMMANDE') {
      return 'AFTER_SURVEY';
    }
    if (code.startsWith('COMPLEMENT')) {
      return 'COMPLEMENT';
    }
    return 'INITIAL';
  }

  isInitialDocument(doc: PieceJointeMeta): boolean {
    return this.normalizeDocumentStage(doc) === 'INITIAL';
  }

  isAfterSurveyDocument(doc: PieceJointeMeta): boolean {
    return this.normalizeDocumentStage(doc) === 'AFTER_SURVEY';
  }

  isComplementDocument(doc: PieceJointeMeta): boolean {
    return this.normalizeDocumentStage(doc) === 'COMPLEMENT';
  }

  private normalizeWorkflowAction(action: any): string {
    if (action === null || action === undefined) return '';
    const str = String(action).trim();
    switch (str) {
      case '0':
      case 'Creation':
        return 'Creation';
      case '1':
      case 'Validation':
        return 'Validation';
      case '2':
      case 'Complement':
        return 'Complement';
      case '3':
      case 'Rejet':
        return 'Rejet';
      case '4':
      case 'Transfert':
        return 'Transfert';
      case '5':
      case 'ComplementSubmitted':
        return 'ComplementSubmitted';
      case '6':
      case 'PaymentInitiated':
        return 'PaymentInitiated';
      case '7':
      case 'PaymentProofUploaded':
        return 'PaymentProofUploaded';
      case '8':
      case 'PaymentFacilityValidated':
        return 'PaymentFacilityValidated';
      case '9':
      case 'PaymentCompleted':
        return 'PaymentCompleted';
      case '10':
      case 'QuoteRefreshRequested':
        return 'QuoteRefreshRequested';
      case '11':
      case 'CorrectionPrestationSic':
        return 'CorrectionPrestationSic';
      case '12':
      case 'DevisValidatedByOffice':
        return 'DevisValidatedByOffice';
      case '13':
      case 'VoirieRequested':
        return 'VoirieRequested';
      case '14':
      case 'VoirieUploaded':
        return 'VoirieUploaded';
      case '15':
      case 'VoirieValidated':
        return 'VoirieValidated';
      case '16':
      case 'VoirieRejected':
        return 'VoirieRejected';
      default:
        return str;
    }
  }

  getHistoryEventTitle(event: any): string {
    const action = this.normalizeWorkflowAction(event?.action);
    const comment = (event?.commentaire || '').trim();
    const isAr = this.isAr();

    if (action === 'Creation' || /Soumission initiale/i.test(comment)) {
      return isAr ? 'تقديم الطلب الأولي' : 'Soumission initiale de la demande';
    }

    if (action === 'ComplementSubmitted' || /Le citoyen a transmis les documents/i.test(comment)) {
      return isAr ? 'تم إرسال الوثائق الإضافية' : 'Documents complémentaires transmis';
    }

    if (action === 'CorrectionPrestationSic' || (/prestation\s+SIC/i.test(comment) && /corrig[ée]/i.test(comment))) {
      return isAr ? 'تصحيح رقم معاملة التطهير (SIC)' : 'Correction de la prestation SIC';
    }

    if (action === 'PaymentInitiated' || (/ClickToPay/i.test(comment) && /initi[ée]/i.test(comment))) {
      return isAr ? 'بدء عملية الدفع الإلكتروني' : 'Paiement en ligne initié';
    }

    if (action === 'PaymentCompleted' || /Traitement administratif SIC/i.test(comment)) {
      return isAr ? 'تأكيد المعالجة الإدارية للدفع' : 'Traitement administratif du paiement';
    }

    if (action === 'PaymentProofUploaded' || /Justificatif de virement/i.test(comment)) {
      return isAr ? 'تم إرسال وصل الدفع' : 'Justificatif de virement transmis';
    }

    if (action === 'PaymentFacilityValidated' || /Lettre d'engagement signée/i.test(comment)) {
      return isAr ? 'تأكيد التزام التسهيلات' : 'Engagement de facilité validé';
    }

    if (action === 'Validation' || /prestation\s+SIC/i.test(comment)) {
      if (/prestation\s+SIC/i.test(comment)) {
        return isAr ? 'تعيين رقم المعاملة لدى الديوان (SIC)' : 'Attribution du numéro de prestation SIC';
      }
      return isAr ? 'المصادقة على طلب الربط' : 'Demande de branchement validée';
    }

    if (action === 'Complement' || /Demande de documents compl[ée]mentaires/i.test(comment)) {
      return isAr ? 'طلب وثائق تكميلية' : 'Demande de documents complémentaires';
    }

    if (action === 'Rejet') {
      return isAr ? 'رفض طلب الربط' : 'Demande de branchement rejetée';
    }

    if (action === 'Transfert') {
      return isAr ? 'إحالة الملف' : 'Transfert du dossier';
    }

    if (action === 'QuoteRefreshRequested') {
      return isAr ? 'طلب تحيين عرض السعر' : 'Actualisation du devis demandée';
    }

    if (action === 'DevisValidatedByOffice') {
      return isAr ? 'المصادقة على عرض السعر' : 'Devis validé par l\'agence commerciale';
    }

    if (action === 'VoirieRequested' || /Autorisation de voirie requise/i.test(comment)) {
      return isAr ? 'طلب ترخيص إشغال الطريق' : 'Autorisation de voirie requise';
    }

    if (action === 'VoirieUploaded' || /Dépôt de l'autorisation de voirie/i.test(comment)) {
      return isAr ? 'إيداع ترخيص إشغال الطريق' : 'Dépôt de l\'autorisation de voirie';
    }

    if (action === 'VoirieValidated' || /Autorisation de voirie validée/i.test(comment)) {
      return isAr ? 'المصادقة على ترخيص إشغال الطريق' : 'Autorisation de voirie validée';
    }

    if (action === 'VoirieRejected' || /Autorisation de voirie refusée/i.test(comment)) {
      return isAr ? 'رفض ترخيص إشغال الطريق' : 'Autorisation de voirie refusée';
    }

    // Status fallback: If statutNouveau is available, translate it through getStatusLabel
    if (event?.statutNouveau) {
      return this.getStatusLabel(event.statutNouveau);
    }

    return isAr ? (event?.action || '') : (event?.action || '');
  }

  sanitizeHistoryMessage(message: string): string {
    if (!message) return '';
    // Split on French, English or Arabic "commentaire interne" markers
    const parts = message.split(/commentaire interne|internal comment|تعليق داخلي/i);
    return parts[0].trim().replace(/[.:-\s،]+$/, '');
  }

  getHistoryCommentData(event: any): {
    type: 'creation' | 'validation' | 'complement' | 'complement_submitted' | 'sic_correction' | 'payment_initiated' | 'payment_completed' | 'payment_proof' | 'payment_facility' | 'rejet' | 'voirie_requested' | 'voirie_uploaded' | 'voirie_validated' | 'voirie_rejected' | 'raw';
    text?: string;
    prestationNumber?: string;
    operator?: string;
    paymentMode?: string;
    paymentAmount?: string;
    requestedDocs?: string;
    adminNote?: string;
  } | null {
    if (!event) return null;
    const action = this.normalizeWorkflowAction(event.action);
    const comment = (event.commentaire || '').trim();

    if (action === 'Creation' || /Soumission initiale/i.test(comment)) {
      return { type: 'creation' };
    }

    if (action === 'ComplementSubmitted' || /Le citoyen a transmis les documents/i.test(comment)) {
      return { type: 'complement_submitted' };
    }

    if (action === 'CorrectionPrestationSic' || (/prestation\s+SIC/i.test(comment) && /corrig[ée]/i.test(comment))) {
      return { type: 'sic_correction' };
    }

    if (action === 'PaymentInitiated' || (/ClickToPay/i.test(comment) && /initi[ée]/i.test(comment))) {
      return { type: 'payment_initiated' };
    }

    if (action === 'PaymentCompleted' || /Traitement administratif SIC/i.test(comment)) {
      const agentMatch = /agent\s+([^\s]+)/i.exec(comment);
      const modeMatch = /Mode:\s*([^,\)]+)/i.exec(comment);
      const amountMatch = /Montant:\s*([^\)]+)/i.exec(comment);
      return {
        type: 'payment_completed',
        operator: agentMatch ? agentMatch[1] : (event.operatorLogin || event.operatorDisplayName || ''),
        paymentMode: modeMatch ? modeMatch[1].trim() : '',
        paymentAmount: amountMatch ? amountMatch[1].trim() : ''
      };
    }

    if (action === 'PaymentProofUploaded' || /Justificatif de virement/i.test(comment)) {
      return { type: 'payment_proof' };
    }

    if (action === 'PaymentFacilityValidated' || /Lettre d'engagement signée/i.test(comment)) {
      return { type: 'payment_facility' };
    }

    if (action === 'Validation' || /prestation\s+SIC/i.test(comment)) {
      const sicMatch = /prestation\s+SIC:\s*([0-9a-zA-Z_-]+)/i.exec(comment) || /SIC:\s*([0-9a-zA-Z_-]+)/i.exec(comment);
      const prestNum = sicMatch ? sicMatch[1] : (this.selectedDemande()?.numeroPrestationSic || '');
      return {
        type: 'validation',
        prestationNumber: prestNum
      };
    }

    if (action === 'Complement' || /Demande de documents compl[ée]mentaires/i.test(comment)) {
      let requestedDocs = '';
      let adminNote = '';
      const docMatch = /Demande de documents compl[ée]mentaires:\s*([^.]+)/i.exec(comment);
      if (docMatch) {
        requestedDocs = docMatch[1].trim();
      }
      const noteMatch = /Commentaire:\s*(.*)$/i.exec(comment);
      if (noteMatch) {
        adminNote = this.sanitizeHistoryMessage(noteMatch[1]);
      } else if (!docMatch && comment) {
        adminNote = this.sanitizeHistoryMessage(comment);
      }
      return {
        type: 'complement',
        requestedDocs,
        adminNote
      };
    }

    if (action === 'Rejet' || /Motif:/i.test(comment)) {
      const motifMatch = /Motif:\s*(.*)$/i.exec(comment);
      return {
        type: 'rejet',
        adminNote: motifMatch ? this.sanitizeHistoryMessage(motifMatch[1]) : (this.selectedDemande()?.motifRejet || this.sanitizeHistoryMessage(comment))
      };
    }

    if (action === 'VoirieRequested' || /Autorisation de voirie requise/i.test(comment)) {
      return { type: 'voirie_requested' };
    }

    if (action === 'VoirieUploaded' || /Dépôt de l'autorisation de voirie/i.test(comment)) {
      return { type: 'voirie_uploaded' };
    }

    if (action === 'VoirieValidated' || /Autorisation de voirie validée/i.test(comment)) {
      return { type: 'voirie_validated' };
    }

    if (action === 'VoirieRejected' || /Autorisation de voirie refusée/i.test(comment)) {
      const motifMatch = /Motif:\s*(.*)$/i.exec(comment);
      return {
        type: 'voirie_rejected',
        adminNote: motifMatch ? this.sanitizeHistoryMessage(motifMatch[1]) : (this.selectedDemande()?.motifRejetVoirie || this.sanitizeHistoryMessage(comment))
      };
    }

    const sanitized = this.sanitizeHistoryMessage(comment);
    if (sanitized) {
      return {
        type: 'raw',
        text: sanitized
      };
    }

    return null;
  }

  getHistoryEventComment(event: any): string {
    const data = this.getHistoryCommentData(event);
    if (!data) return '';
    const isAr = this.isAr();
    switch (data.type) {
      case 'creation':
        return isAr ? 'إيداع الطلب الأولي بنجاح عبر البوابة الرقمية.' : 'Soumission initiale de la demande via le portail.';
      case 'complement_submitted':
        return isAr ? 'قام المواطن بتقديم الوثائق التكميلية المطلوبة.' : 'Le citoyen a transmis les documents complémentaires demandés.';
      case 'sic_correction':
        return isAr ? 'تم تصحيح رقم معاملة التطهير (SIC).' : 'Le numéro de prestation SIC a été corrigé.';
      case 'payment_initiated':
        return isAr
          ? 'تم بدء عملية الدفع الإلكتروني من قبل المواطن عبر ClickToPay. التوجيه نحو منصة الدفع الآمنة.'
          : 'Paiement en ligne initié par le citoyen via ClickToPay. Redirection vers la passerelle sécurisée.';
      case 'payment_completed':
        return isAr
          ? `تمت المصادقة على المعالجة الإدارية لدى (SIC) من قبل العون ${data.operator || ''} لخلاص عرض السعر (طريقة الدفع: ${data.paymentMode || ''}، المبلغ: ${data.paymentAmount || ''}).`
          : `Traitement administratif SIC validé par l'agent ${data.operator || ''} pour le paiement de devis (Mode : ${data.paymentMode || ''}, Montant : ${data.paymentAmount || ''}).`;
      case 'validation':
        return data.prestationNumber
          ? (isAr ? `تعيين رقم المعاملة لدى الديوان (SIC): ${data.prestationNumber}` : `Attribution du numéro de prestation SIC : ${data.prestationNumber}`)
          : (isAr ? 'تمت المصادقة بنجاح على طلب الربط.' : 'Demande de branchement validée avec succès.');
      case 'complement':
        return `${isAr ? 'طلب وثائق تكميلية: ' : 'Documents demandés : '}${data.requestedDocs || ''}${data.adminNote ? (isAr ? ' ملاحظة: ' : ' Commentaire : ') + data.adminNote : ''}`;
      case 'rejet':
        return isAr ? `تم رفض طلب الربط.${data.adminNote ? ' السبب: ' + data.adminNote : ''}` : `Demande de branchement rejetée.${data.adminNote ? ' Motif : ' + data.adminNote : ''}`;
      case 'voirie_requested':
        return isAr ? 'طلب ترخيص إشغال الطريق من قبل الإدارة.' : 'Autorisation de voirie requise par l\'administration.';
      case 'voirie_uploaded':
        return isAr ? 'قام المواطن بإيداع ترخيص إشغال الطريق بنجاح.' : 'Le citoyen a déposé l\'autorisation de voirie.';
      case 'voirie_validated':
        return isAr ? 'تمت المصادقة على ترخيص إشغال الطريق من قبل الإدارة.' : 'Autorisation de voirie validée avec succès par l\'administration.';
      case 'voirie_rejected':
        return isAr ? `تم رفض ترخيص إشغال الطريق.${data.adminNote ? ' السبب: ' + data.adminNote : ''}` : `Autorisation de voirie refusée par l\'administration.${data.adminNote ? ' Motif : ' + data.adminNote : ''}`;
      default:
        return data.text || '';
    }
  }

  protected get documentsFournis(): PieceJointeMeta[] {
    const demand = this.selectedDemande();
    if (!demand || !demand.piecesJointes) {
      return [];
    }

    return (demand.piecesJointes as PieceJointeMeta[]).filter(doc => {
      return doc.uploaded && this.isInitialDocument(doc);
    });
  }

  protected get isAfterSurveyStageActive(): boolean {
    const demand = this.selectedDemande();
    if (!demand) return false;
    const vStatus = (demand.statutVoirie || '').toUpperCase();
    return vStatus === 'REQUISE' || vStatus === 'SOUMISE' || vStatus === 'VALIDEE' || vStatus === 'REFUSEE';
  }

  protected get piecesJointesAfterSurvey(): PieceJointeMeta[] {
    const demand = this.selectedDemande();
    if (!demand || !demand.piecesJointes) {
      return [];
    }

    let docs = (demand.piecesJointes as PieceJointeMeta[]).filter(doc => {
      return this.isAfterSurveyDocument(doc);
    });

    const vStatus = (demand.statutVoirie || '').toUpperCase();
    const hasVoirieActive = vStatus === 'REQUISE' || vStatus === 'SOUMISE' || vStatus === 'VALIDEE' || vStatus === 'REFUSEE';

    if (!hasVoirieActive) {
      docs = docs.filter(doc => (doc.code || '').toUpperCase() !== 'DEMANDE_VOIRIE' || doc.uploaded);
    }

    const hasVoirieDoc = docs.some(d => (d.code || '').toUpperCase() === 'DEMANDE_VOIRIE');

    if (hasVoirieActive && !hasVoirieDoc) {
      const syntheticVoirieDoc: PieceJointeMeta = {
        code: 'DEMANDE_VOIRIE',
        name: 'DEMANDE_VOIRIE',
        libelle: 'Autorisation de voirie',
        libelleAr: 'ترخيص إشغال الطريق',
        stage: 'AFTER_SURVEY',
        required: true,
        uploaded: false
      };
      return [syntheticVoirieDoc, ...docs];
    }

    return docs;
  }

  protected get piecesJointesComplementaires(): PieceJointeMeta[] {
    const demand = this.selectedDemande();
    if (!demand || !demand.piecesJointes) {
      return [];
    }

    return (demand.piecesJointes as PieceJointeMeta[]).filter(doc => {
      return this.isComplementDocument(doc);
    });
  }

  protected downloadingVoirieTemplate = signal<boolean>(false);

  protected onDownloadVoirieTemplate(): void {
    this.downloadingVoirieTemplate.set(true);
    this.service.downloadVoirieTemplate()
      .pipe(finalize(() => this.downloadingVoirieTemplate.set(false)))
      .subscribe({
        next: (blob) => {
          const url = window.URL.createObjectURL(blob);
          const a = document.createElement('a');
          a.href = url;
          a.download = 'Modele_Demande_Autorisation_Voirie_ONAS.pdf';
          document.body.appendChild(a);
          a.click();
          document.body.removeChild(a);
          window.URL.revokeObjectURL(url);
        },
        error: (err) => {
          console.warn('Official template not found or download error', err);
          const isAr = this.isAr();
          this.messageService.add({
            severity: 'info',
            summary: isAr ? 'نموذج إشغال الطريق' : 'Modèle d\'autorisation de voirie',
            detail: isAr
              ? 'النموذج الرسمي غير متوفر حالياً للتحميل المباشر. يرجى الحصول عليه من فرع الديوان أو مصالح البلدية المعنية.'
              : 'Le modèle officiel n\'est pas disponible en téléchargement direct. Veuillez vous rapprocher de votre district ONAS ou de la commune.',
            life: 8000
          });
        }
      });
  }



  protected uploadingDocCode: string | null = null;
  protected deletingDocCode: string | null = null;
  protected submittingComplement = signal<boolean>(false);

  protected triggerFileInput(id: string) {
    const el = document.getElementById(id);
    if (el) el.click();
  }

  protected onUploadComplementaryFile(event: any, code: string) {
    const file = event.target.files?.[0];
    if (!file) return;

    this.uploadingDocCode = code;
    this.service.uploadDocument(this.selectedDemande().id, code, file)
      .pipe(finalize(() => this.uploadingDocCode = null))
      .subscribe({
        next: (updatedDemand) => {
          this.selectedDemande.set({
            ...updatedDemand,
            rawEtat: updatedDemand.etat || this.getRawEtatFromStatus(updatedDemand.status)
          });
          this.loadDemandes(this.filterForm.value);
          this.messageService.add({
            severity: 'success',
            summary: this.translate.instant('lbl_success') || 'Succès',
            detail: this.isAr() ? 'تم تحميل الملف بنجاح.' : 'Fichier téléversé avec succès.'
          });
        },
        error: (err) => {
          console.error('Failed to upload complementary document', err);
          this.messageService.add({
            severity: 'error',
            summary: this.translate.instant('lbl_error') || 'Erreur',
            detail: err.error?.message || (this.isAr() ? 'خطأ أثناء تحميل الملف.' : 'Erreur lors du téléversement.')
          });
        }
      });
  }

  protected onDeleteComplementaryFile(code: string, stage?: string) {
    this.deletingDocCode = code;
    this.service.deleteDocument(this.selectedDemande().id, code, stage)
      .pipe(finalize(() => this.deletingDocCode = null))
      .subscribe({
        next: (updatedDemand) => {
          this.selectedDemande.set({
            ...updatedDemand,
            rawEtat: updatedDemand.etat || this.getRawEtatFromStatus(updatedDemand.status)
          });
          this.loadDemandes(this.filterForm.value);
          this.messageService.add({
            severity: 'success',
            summary: this.translate.instant('lbl_success') || 'Succès',
            detail: this.isAr() ? 'تم حذف الملف بنجاح.' : 'Fichier supprimé avec succès.'
          });
        },
        error: (err) => {
          console.error('Failed to delete document', err);
          this.messageService.add({
            severity: 'error',
            summary: this.translate.instant('lbl_error') || 'Erreur',
            detail: err.error?.message || (this.isAr() ? 'خطأ أثناء حذف الملف.' : 'Erreur lors de la suppression.')
          });
        }
      });
  }

  protected get canSubmitComplement(): boolean {
    const demand = this.selectedDemande();
    if (!demand || !demand.piecesJointes) return false;

    const missingRequired = (demand.piecesJointes as PieceJointeMeta[]).some(doc => {
      return doc.stage && doc.stage.toUpperCase() === 'COMPLEMENT' && doc.required && !doc.uploaded;
    });

    return !missingRequired;
  }

  protected confirmSubmitComplement(): void {
    if (!this.canSubmitComplement) {
      return;
    }

    const demand = this.selectedDemande();
    const reqDocs = this.piecesJointesComplementaires;
    const uploadedDocs = reqDocs.filter(d => d.uploaded);

    // Build the summary HTML message
    const isAr = this.isAr();
    const summaryTitle = isAr ? 'ملخص الوثائق' : 'Résumé des documents';
    const demandLabel = isAr ? 'الطلب' : 'Demande';
    const docsReadyLabel = isAr ? 'الوثائق الجاهزة' : 'Documents prêts';
    const alignClass = isAr ? 'text-right' : 'text-left';

    let summaryHtml = `
      <div class="confirm-summary flex flex-col gap-3 text-xs text-onas-text-body ${alignClass} mt-4 border-t border-slate-100 dark:border-zinc-800 pt-3">
        <div class="font-bold text-[#09549e] mb-1">${summaryTitle} :</div>
        <div class="flex justify-between py-1 border-b border-dashed border-slate-100 dark:border-zinc-800/50">
          <span class="text-onas-text-muted">${demandLabel}:</span>
          <span class="font-mono font-bold">${demand.numeroDemande || demand.draftNumber || ''}</span>
        </div>
        <div class="flex justify-between py-1 border-b border-dashed border-slate-100 dark:border-zinc-800/50">
          <span class="text-onas-text-muted">${docsReadyLabel}:</span>
          <span class="font-bold text-emerald-600 dark:text-emerald-400">${uploadedDocs.length} ${isAr ? 'من' : 'sur'} ${reqDocs.length}</span>
        </div>
        <div class="mt-2">
          <ul class="list-none p-0 m-0 flex flex-col gap-1.5 text-onas-text-muted">
    `;

    reqDocs.forEach(d => {
      const docLabel = isAr ? (d.libelleAr || d.libelle) : d.libelle;
      const statusIcon = d.uploaded
        ? '<i class="pi pi-check-circle text-emerald-500 mr-1.5 ml-1.5"></i>'
        : '<i class="pi pi-times-circle text-red-500 mr-1.5 ml-1.5"></i>';
      summaryHtml += `<li class="flex items-center gap-1">${statusIcon} <span>${docLabel}</span></li>`;
    });

    summaryHtml += `
          </ul>
        </div>
      </div>
    `;

    this.confirmationService.confirm({
      header: this.translate.instant('suivi_branchement.complement.confirm_title'),
      message: this.translate.instant('suivi_branchement.complement.confirm_message').replace(/\n/g, '<br><br>') + summaryHtml,
      icon: 'pi pi-send',
      acceptLabel: this.translate.instant('suivi_branchement.complement.confirm_accept'),
      rejectLabel: this.translate.instant('btn_annuler') || 'Annuler',
      acceptButtonStyleClass: 'p-button-primary rounded-xl font-bold px-4 py-2 text-xs',
      rejectButtonStyleClass: 'p-button-outlined p-button-secondary rounded-xl font-bold px-4 py-2 text-xs mr-2 ml-2',
      accept: () => this.submitComplementFiles()
    });
  }

  protected submitComplementFiles() {
    if (!this.canSubmitComplement) return;

    this.submittingComplement.set(true);
    this.service.validateDemande(this.selectedDemande().id, true)
      .pipe(finalize(() => this.submittingComplement.set(false)))
      .subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: this.translate.instant('lbl_success') || 'Succès',
            detail: this.translate.instant('suivi_branchement.complement_sent')
          });
          this.detailVisible = false;
          this.loadDemandes(this.filterForm.value);
        },
        error: (err) => {
          console.error('Failed to submit complementary files', err);
          const message = err.error?.message || this.translate.instant('suivi_branchement.complement.submit_error');
          this.messageService.add({
            severity: 'error',
            summary: this.translate.instant('lbl_error') || 'Erreur',
            detail: message
          });
        }
      });
  }

  protected filterForm!: FormGroup;
  protected demandes = signal<any[]>([]);
  protected loading = signal<boolean>(false);

  protected detailVisible = false;
  protected pendingPaymentNavigationId: string | null = null;
  protected loadingDetail = signal<boolean>(false);
  protected selectedDemande = signal<any | null>(null);

  protected previewVisible = false;
  protected previewUrl: SafeResourceUrl | null = null;
  private rawPreviewUrl: string | null = null;
  protected previewType: 'pdf' | 'image' | 'unsupported' = 'unsupported';
  protected previewName = '';
  protected loadingPreview = signal<boolean>(false);

  protected get natureOptions() {
    const isAr = this.isAr();
    return [
      { label: isAr ? 'الكل' : 'Toutes', value: '' },
      { label: isAr ? 'ربط بسيط' : 'Branchement simple', value: 'SIMPLE_BRANCHEMENT' },
      { label: isAr ? 'ربط تقسيم' : 'Branchement lotissement', value: 'LOTISSEMENT' }
    ];
  }

  protected get statusOptions() {
    const isAr = this.isAr();
    return [
      { label: isAr ? 'الكل' : 'Tous', value: '' },
      { label: isAr ? 'في انتظار المرفقات' : 'En attente de pièces jointes', value: '1' },
      { label: isAr ? 'في طور المعالجة' : 'En cours de traitement', value: '2' },
      { label: isAr ? 'مقبول' : 'Validée', value: '3' },
      { label: isAr ? 'مرفوض' : 'Rejetée', value: '4' },
      { label: isAr ? 'مستندات إضافية مطلوبة' : 'Complément demandé', value: '5' }
    ];
  }

  ngOnInit() {
    this.initForm();
    this.loadDemandes();
    this.route.queryParams.subscribe(params => {
      const demandId = params['id'];
      const section = params['section'];
      if (demandId) {
        this.viewDetail(demandId, section);
      }
    });
  }

  private initForm() {
    this.filterForm = this.fb.group({
      numeroDemande: [''],
      nature: [''],
      etat: [''],
      contrat: ['']
    });
  }

  protected loadDemandes(filters: any = {}) {
    this.loading.set(true);
    this.service.getMesDemandes(filters)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (data) => {
          this.demandes.set(data);
        },
        error: (err) => {
          console.error('Failed to load demandes', err);
        }
      });
  }

  protected onSearch() {
    this.loadDemandes(this.filterForm.value);
  }

  protected onReset() {
    this.filterForm.reset({
      numeroDemande: '',
      nature: '',
      etat: '',
      contrat: ''
    });
    this.loadDemandes();
  }

  protected viewDetail(id: string, targetSection?: string) {
    this.detailVisible = true;
    this.loadingDetail.set(true);
    this.service.getById(id)
      .pipe(finalize(() => this.loadingDetail.set(false)))
      .subscribe({
        next: (data) => {
          const rawEtat = data.etat || this.getRawEtatFromStatus(data.status);
          this.selectedDemande.set({
            ...data,
            rawEtat: rawEtat
          });
          const vStatus = (data.statutVoirie || '').toUpperCase();
          if (targetSection === 'voirie' || vStatus === 'REQUISE' || vStatus === 'REFUSEE') {
            setTimeout(() => {
              const el = document.getElementById('voirie-section');
              if (el) {
                el.scrollIntoView({ behavior: 'smooth', block: 'start' });
              }
            }, 300);
          } else if (rawEtat === '5') {
            setTimeout(() => {
              const el = document.getElementById('complement-section');
              if (el) {
                el.scrollIntoView({ behavior: 'smooth', block: 'start' });
              }
            }, 300);
          }
        },
        error: (err) => {
          console.error('Failed to load detail', err);
          this.detailVisible = false;
        }
      });
  }

  protected continueDemande(id: string) {
    this.store.resumeDraft(id, () => {
      this.router.navigate(['/branchement/nouvelle-demande']);
    });
  }

  protected navigateToPayment(demandeId: string) {
    this.pendingPaymentNavigationId = demandeId;
    this.detailVisible = false;
  }

  protected onDetailDialogHide() {
    if (this.pendingPaymentNavigationId) {
      const targetId = this.pendingPaymentNavigationId;
      this.pendingPaymentNavigationId = null;
      this.router.navigate(['/branchement/paiement', targetId]);
    }
  }

  protected viewQuoteDocument(demande: any) {
    this.previewName = this.isAr() ? 'عرض سعر الربط' : 'Devis de branchement';
    this.previewType = 'pdf';
    this.previewVisible = true;
    this.loadingPreview.set(true);

    this.paiementDevisService.getQuoteContext(demande.id).subscribe({
      next: (ctx) => {
        if (ctx && ctx.quotes && ctx.quotes.length > 0) {
          const firstQuote = ctx.quotes[0];
          this.paiementDevisService.getQuoteDocument(demande.id, firstQuote.id, false)
            .pipe(finalize(() => this.loadingPreview.set(false)))
            .subscribe({
              next: (blob) => {
                if (blob && blob.size > 0) {
                  this.rawPreviewUrl = window.URL.createObjectURL(blob);
                  this.previewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPreviewUrl);
                } else {
                  this.showQuoteError('EMPTY_BLOB');
                }
              },
              error: (err) => {
                this.handleQuoteHttpError(err);
              }
            });
        } else {
          this.loadingPreview.set(false);
          this.showQuoteError('NO_QUOTE');
        }
      },
      error: (err) => {
        this.loadingPreview.set(false);
        this.handleQuoteHttpError(err);
      }
    });
  }

  private handleQuoteHttpError(err: any) {
    this.closePreview();
    let detail = this.isAr()
      ? 'حدث خطأ أثناء تحميل عرض السعر. يرجى المحاولة مرة أخرى.'
      : 'Une erreur est survenue lors du chargement du devis. Veuillez réessayer.';

    if (err && err.status) {
      switch (err.status) {
        case 401:
          detail = this.isAr()
            ? 'انتهت صلاحية الجلسة الخاصة بك. يرجى إعادة الاتصال.'
            : 'Votre session a expiré. Veuillez vous reconnecter.';
          break;
        case 403:
          detail = this.isAr()
            ? 'غير مسموح لك بالاطلاع على هذا العرض.'
            : 'Vous n\'êtes pas autorisé à consulter ce devis.';
          break;
        case 404:
          detail = this.isAr()
            ? 'عرض السعر غير موجود.'
            : 'Le document du devis est introuvable.';
          break;
        case 409:
          detail = this.isAr()
            ? 'عرض السعر هذا لم يعد متوفرًا في نسخته الحالية.'
            : 'Ce devis n\'est plus disponible dans sa version actuelle.';
          break;
        case 500:
        default:
          detail = this.isAr()
            ? 'حدث خطأ أثناء تحميل عرض السعر. يرجى المحاولة مرة أخرى.'
            : 'Une erreur est survenue lors du chargement du devis. Veuillez réessayer.';
          break;
      }
    }

    this.messageService.add({
      severity: 'error',
      summary: this.isAr() ? 'خطأ' : 'Erreur',
      detail: detail
    });
  }

  private showQuoteError(code: string) {
    this.closePreview();
    let detail = '';
    if (code === 'NO_QUOTE') {
      detail = this.isAr() ? 'لا يوجد عرض سعر متاح.' : 'Aucun devis disponible.';
    } else {
      detail = this.isAr() ? 'مستند عرض السعر فارغ.' : 'Le document du devis est vide.';
    }
    this.messageService.add({
      severity: 'error',
      summary: this.isAr() ? 'خطأ' : 'Erreur',
      detail: detail
    });
  }

  protected downloadDocument(idBranchement: string, doc: any) {
    this.service.getDocumentBlob(idBranchement, doc.code, true, doc.stage).subscribe({
      next: (blob) => {
        const url = window.URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = doc.name || 'document';
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        window.URL.revokeObjectURL(url);
      },
      error: (err) => {
        console.error('Erreur lors du téléchargement du fichier', err);
      }
    });
  }

  protected previewDocument(idBranchement: string, doc: any) {
    this.previewName = doc.name || '';
    this.previewVisible = true;
    this.loadingPreview.set(true);
    this.previewUrl = null;
    this.previewType = 'unsupported';

    const mime = (doc.mimeType || '').toLowerCase();
    if (mime === 'application/pdf') {
      this.previewType = 'pdf';
    } else if (mime.startsWith('image/')) {
      this.previewType = 'image';
    } else {
      this.previewType = 'unsupported';
      this.loadingPreview.set(false);
      return;
    }

    this.service.getDocumentBlob(idBranchement, doc.code, false, doc.stage)
      .pipe(finalize(() => this.loadingPreview.set(false)))
      .subscribe({
        next: (blob) => {
          this.rawPreviewUrl = window.URL.createObjectURL(blob);
          this.previewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPreviewUrl);
        },
        error: (err) => {
          console.error('Erreur lors du chargement de l\'aperçu', err);
          this.closePreview();
        }
      });
  }

  protected closePreview() {
    this.previewVisible = false;
    this.previewUrl = null;
    if (this.rawPreviewUrl) {
      window.URL.revokeObjectURL(this.rawPreviewUrl);
      this.rawPreviewUrl = null;
    }
  }

  protected downloadDirectlyFromPreview() {
    if (this.selectedDemande() && this.previewName) {
      if (this.previewName.includes('Devis') || this.previewName.includes('عرض سعر')) {
        this.paiementDevisService.getQuoteContext(this.selectedDemande().id).subscribe({
          next: (ctx) => {
            if (ctx && ctx.quotes && ctx.quotes.length > 0) {
              const firstQuote = ctx.quotes[0];
              const numDemande = this.selectedDemande().draftNumber || this.selectedDemande().numeroDemande || this.selectedDemande().id;
              const rawFileName = `Devis_Branchement_${numDemande}_${firstQuote.id}.pdf`;
              const cleanFileName = rawFileName.replace(/[/\\?%*:|"<>]/g, '_');

              this.paiementDevisService.getQuoteDocument(this.selectedDemande().id, firstQuote.id, true).subscribe({
                next: (blob) => {
                  if (blob && blob.size > 0) {
                    const url = window.URL.createObjectURL(blob);
                    const a = document.createElement('a');
                    a.href = url;
                    a.download = cleanFileName;
                    document.body.appendChild(a);
                    a.click();
                    document.body.removeChild(a);
                    window.URL.revokeObjectURL(url);
                  } else {
                    this.showQuoteError('EMPTY_BLOB');
                  }
                },
                error: (err) => this.handleQuoteHttpError(err)
              });
            } else {
              this.showQuoteError('NO_QUOTE');
            }
          },
          error: (err) => this.handleQuoteHttpError(err)
        });
        return;
      }

      const doc = this.selectedDemande().piecesJointes.find((d: any) => d.name === this.previewName);
      if (doc) {
        this.downloadDocument(this.selectedDemande().id, doc);
      }
    }
  }

  protected getFileIconClass(mimeType?: string): string {
    if (!mimeType) return 'pi-file';
    const mime = mimeType.toLowerCase();
    if (mime.startsWith('image/')) return 'pi-image';
    if (mime === 'application/pdf') return 'pi-file-pdf';
    return 'pi-file';
  }

  protected getNatureLabel(nature: string): string {
    switch (nature) {
      case 'SIMPLE_BRANCHEMENT':
        return 'Branchement simple';
      case 'LOTISSEMENT':
        return 'Lotissement (Subdivision)';
      default:
        return nature || '';
    }
  }

  protected getCategorieLabel(cat: string): string {
    if (!cat) return '';
    const key = `branchement.cat_list.${cat.toLowerCase()}`;
    const translated = this.translate.instant(key);
    if (translated && translated !== key) {
      return translated;
    }
    switch (cat) {
      case 'PARTICULIER':
      case 'PARTICULIER_DOMESTIQUE': return 'Particulier / Domestique';
      case 'INDUSTRIEL_TOURISTIQUE':
      case 'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES': return 'Industriel / Touristique / Activités polluantes';
      case 'BON_COMMANDE':
      case 'ADMINISTRATION_BONCOMMANDE': return 'Administration - Bon de commande';
      case 'LOTISSEMENT': return 'Lotissement';
      default: return cat;
    }
  }

  protected getStatusSeverity(etat: string | undefined): "success" | "secondary" | "info" | "warn" | "danger" | "contrast" {
    return getBranchementStatusSeverity(etat);
  }

  private getRawEtatFromStatus(status: string | undefined): string {
    if (!status) return '1';
    switch (status) {
      case 'Brouillon': return '0';
      case 'En attente de pièces jointes': return '1';
      case 'En cours de traitement': return '2';
      case 'Validée': return '3';
      case 'Rejetée': return '4';
      case 'Complément demandé': return '5';
      case 'Paiement confirmé': return '10';
      default: return '1';
    }
  }

  protected getStatusLabel(status: string | undefined, etat?: string | undefined): string {
    const isAr = this.isAr();
    const resolvedEtat = etat || this.getRawEtatFromStatus(status);
    return getBranchementStatusLabel(resolvedEtat, isAr);
  }

  protected isAr(): boolean {
    return this.translate.currentLang === 'ar';
  }

  protected getDocStatusLabel(status: string | undefined): string {
    return getDocumentStatusLabel(status, this.isAr());
  }

  protected getDocStatusSeverity(status: string | undefined): any {
    return getDocumentStatusSeverity(status);
  }

  protected getPayStatusLabel(status: string | undefined): string {
    return getPaymentStatusLabel(status, this.isAr());
  }

  protected getPayStatusSeverity(status: string | undefined): any {
    return getPaymentStatusSeverity(status);
  }

  protected formatBytes(bytes?: number): string {
    if (!bytes) return '0 B';
    const k = 1024;
    const sizes = ['B', 'KB', 'MB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(1)) + ' ' + sizes[i];
  }
}
