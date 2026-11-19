import { Component, OnInit, inject, signal, DestroyRef, OnDestroy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { MessageService, ConfirmationService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { HttpResponse } from '@angular/common/http';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { AdminBranchementService } from '../../core/services/branchement.service';
import { LanguageService } from '../../core/services/language.service';
import { BranchementAdminDetailDto, PieceJointeDto, AdminDevisDto, FacilityPaymentAdminDto } from '../../core/models/branchement.model';
import { getBranchementStatusLabelKey, getBranchementStatusSeverity, getDocumentStatusLabel, getDocumentStatusSeverity, getPaymentStatusLabel, getPaymentStatusSeverity, getVoirieStatusLabel, getVoirieStatusSeverity } from '../../core/constants/branchement.constants';
import { ApiMessageService } from '../../core/services/api-message.service';
import { LoaderStore } from '../../core/ui/loader.store';
import { BranchementStatusSummaryComponent } from '../../shared/components/branchement-status-summary.component';
import { CommunicationCreateDialogComponent } from '../notifications/components/communication-create-dialog.component';

@Component({
  selector: 'app-branchement-detail',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    TranslateModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    DialogModule,
    SelectModule,
    InputTextModule,
    TextareaModule,
    EmptyStateComponent,
    BranchementStatusSummaryComponent,
    CommunicationCreateDialogComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen" [dir]="isAr() ? 'rtl' : 'ltr'">
      
      <!-- Breadcrumb -->
      <nav class="flex mb-2 text-start" aria-label="Breadcrumb">
        <ol class="inline-flex items-center space-x-1 md:space-x-2 rtl:space-x-reverse">
          <li class="inline-flex items-center">
            <a routerLink="/dashboard" class="inline-flex items-center text-xs font-semibold text-onas-text-muted hover:text-onas-ui-text-accent transition-colors">
              <i class="pi pi-home me-2"></i>
              {{ 'common.home' | translate }}
            </a>
          </li>
          <li>
            <div class="flex items-center">
              <i class="pi pi-chevron-right text-[10px] text-onas-text-muted mx-2 rtl:rotate-180"></i>
              <a routerLink="/gestion-branchements" class="text-xs font-semibold text-onas-text-muted hover:text-onas-ui-text-accent transition-colors">
                {{ 'gestion_branchements.title' | translate }}
              </a>
            </div>
          </li>
          <li aria-current="page">
            <div class="flex items-center">
              <i class="pi pi-chevron-right text-[10px] text-onas-text-muted mx-2 rtl:rotate-180"></i>
              <span class="text-xs font-semibold text-onas-text-title">
                {{ 'gestion_branchements.col_actions' | translate }}
              </span>
            </div>
          </li>
        </ol>
      </nav>

      <!-- Page En-tête -->
      <div class="flex flex-col sm:flex-row sm:items-center justify-between border-b border-onas-border-subtle/30 pb-4 gap-4 text-start">
        <div class="flex flex-col gap-1.5" *ngIf="demande()">
          <h1 class="text-lg lg:text-xl font-black text-onas-text-title leading-tight flex flex-wrap items-center gap-3">
            <span>{{ 'gestion_branchements.detail_title' | translate }}</span>
            <span class="text-onas-ui-text-accent font-black select-all">
              <bdi>{{ demande()?.numeroDemande || '-' }}</bdi>
            </span>
          </h1>
          
          <app-branchement-status-summary 
            [etat]="demande()?.etat"
            [statutDocuments]="demande()?.statutDocuments"
            [statutVoirie]="demande()?.statutVoirie"
            [documents]="demande()?.piecesJointes"
            [statutPaiement]="demande()?.statutPaiement"
            [dateCreation]="demande()?.dateDepot"
            [libelleArrondissement]="demande()?.libelleArrondissement || demande()?.codeArrondissement"
            [variant]="'admin'"
            [styleClass]="'items-start'">
          </app-branchement-status-summary>
        </div>
        <p-button 
          [label]="isAr() ? 'عودة' : 'Retour'" 
          [icon]="isAr() ? 'pi pi-arrow-right' : 'pi pi-arrow-left'" 
          [text]="true"
          severity="secondary" 
          routerLink="/gestion-branchements"
          styleClass="rounded-xl font-bold px-4 py-2.5 text-xs border border-onas-border-card hover:bg-onas-ui-hover">
        </p-button>
      </div>

      <div class="grid grid-cols-1 lg:grid-cols-3 gap-8" *ngIf="demande()">
        
        <!-- Colonne Gauche: Détails Demande + Adresse -->
        <div class="lg:col-span-1 flex flex-col gap-8">
          
          <!-- 1. Informations de la demande -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start">
            <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2">
              <i class="pi pi-file text-onas-primary"></i>
              {{ 'gestion_branchements.sec_request_info' | translate }}
            </h3>
            
            <div class="flex flex-col gap-3.5 text-xs">
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.nature' | translate }}</span>
                <span class="font-bold text-[#09549e] dark:text-sky-400">{{ getNatureLabel(demande()!.nature) }}</span>
              </div>

              <div class="flex flex-col gap-0.5" *ngIf="demande()!.nature !== 'LOTISSEMENT'">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.option_sonede' | translate }}</span>
                <span class="font-semibold text-onas-text-body">
                  {{ demande()!.optionSonede === 'EXISTANT' ? ('gestion_branchements.sonede_option_existant' | translate) : ('gestion_branchements.sonede_option_none' | translate) }}
                </span>
              </div>

              <div class="flex flex-col gap-0.5" *ngIf="demande()!.nature !== 'LOTISSEMENT' && demande()!.optionSonede === 'EXISTANT'">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.reference_sonede' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all"><bdi>{{ demande()!.referenceSonede || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5" *ngIf="demande()!.nature === 'LOTISSEMENT'">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.reference_lotissement' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all"><bdi>{{ demande()!.referenceLotissement || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5" *ngIf="demande()!.nature === 'LOTISSEMENT'">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.nombre_lots' | translate }}</span>
                <span class="font-semibold text-onas-text-body"><bdi>{{ demande()!.nombreLots || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.categorie' | translate }}</span>
                <span class="font-semibold text-onas-text-body">{{ getCategorieLabel(demande()!.categorie) }}</span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.execution_travaux' | translate }}</span>
                <span class="font-semibold text-onas-text-body">
                  {{ demande()!.execution === 'ONAS' ? ('gestion_branchements.execution_onas' | translate) : ('gestion_branchements.execution_client' | translate) }}
                </span>
              </div>

              <div class="flex flex-col gap-0.5" *ngIf="demande()!.numeroPrestationSic">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.numero_prestation_sic_oracle' | translate }}</span>
                <div class="flex items-center gap-2 mt-1">
                  <span class="px-2 py-1 bg-emerald-50 dark:bg-emerald-950/20 text-emerald-500 border border-emerald-200 dark:border-emerald-900/50 rounded-lg font-bold text-center select-all flex-1">
                    <bdi>{{ demande()!.numeroPrestationSic }}</bdi>
                  </span>
                  <p-button *ngIf="canModifySicPrestation()"
                            icon="pi pi-pencil"
                            [text]="true"
                            [plain]="true"
                            severity="secondary"
                            (onClick)="openUpdatePrestationDialog()"
                            styleClass="w-8 h-8 rounded-lg flex items-center justify-center p-0"
                            [title]="'gestion_branchements.btn_modifier' | translate">
                  </p-button>
                </div>
              </div>
            </div>
          </div>

          <!-- 2. Adresse du branchement -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start">
            <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2">
              <i class="pi pi-map-marker text-onas-primary"></i>
              {{ 'gestion_branchements.sec_address_info' | translate }}
            </h3>
            
            <div class="flex flex-col gap-3.5 text-xs">
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.adresse_physique' | translate }}</span>
                <span class="font-semibold text-onas-text-body"><bdi>{{ demande()!.adresse }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.code_postal' | translate }}</span>
                <span class="font-semibold text-onas-text-body"><bdi>{{ demande()!.codePostal }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.arrondissement_rattachement' | translate }}</span>
                <span class="font-semibold text-onas-text-body"><bdi>{{ demande()!.libelleArrondissement || demande()!.codeArrondissement || '-' }}</bdi></span>
              </div>
            </div>
          </div>

          <!-- 2b. Section SONEDE -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start" 
               *ngIf="demande()!.optionSonede === 'EXISTANT' || demande()!.referenceSonede">
            <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2">
              <i class="pi pi-info-circle text-onas-primary"></i>
              {{ 'gestion_branchements.sec_sonede_info' | translate }}
            </h3>
            
            <div class="flex flex-col gap-3.5 text-xs">
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.sonede_owner' | translate }}</span>
                <span class="font-bold text-onas-text-title text-sm select-all"><bdi>{{ demande()!.proprietaireSonede || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.reference_sonede' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all"><bdi>{{ demande()!.referenceSonede || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.contrat_sonede' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all"><bdi>{{ demande()!.referenceSonede || '-' }}</bdi></span>
              </div>
            </div>
          </div>
        </div>

        <!-- Colonne Droite: Demandeur + Pièces jointes + Historique + Actions -->
        <div class="lg:col-span-2 flex flex-col gap-8">
          
          <!-- 3. Informations du demandeur -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start">
            <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2">
              <i class="pi pi-user text-onas-primary"></i>
              {{ 'gestion_branchements.sec_applicant_info' | translate }}
            </h3>
            
            <div class="grid grid-cols-1 md:grid-cols-2 gap-4 text-xs">
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.nom_prenom' | translate }}</span>
                <span class="font-bold text-onas-text-title text-sm"><bdi>{{ demande()!.demandeur || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.cin_label' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all"><bdi>{{ demande()!.numeroPieceIdentite || '-' }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.telephone' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all"><bdi>{{ demande()!.telephone }}</bdi></span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'gestion_branchements.email' | translate }}</span>
                <span class="font-semibold text-onas-text-body select-all truncate" [title]="demande()!.email"><bdi>{{ demande()!.email }}</bdi></span>
              </div>
            </div>
          </div>

          <!-- 4. Pièces justificatives -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-6 text-start">
            
            <!-- Section A: Initial Documents -->
            <div>
              <h3 class="text-xs font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2 mb-3">
                <i class="pi pi-file text-onas-primary"></i>
                {{ 'gestion_branchements.documents.initial' | translate }}
              </h3>
              <div class="flex flex-col gap-3">
                <div *ngFor="let doc of piecesJointesInitiales" class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/20 gap-4 text-xs">
                  <div class="flex items-start gap-3 min-w-0">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center flex-shrink-0">
                      <i class="pi" [ngClass]="getFileIconClass(doc.mimeType)"></i>
                    </div>
                    <div class="flex flex-col min-w-0">
                      <span class="font-bold text-onas-text-title text-sm truncate">
                        {{ isAr() ? (doc.libelleAr || doc.libelle) : doc.libelle }}
                      </span>
                      <div class="flex flex-wrap items-center gap-2 text-onas-text-muted mt-1" *ngIf="doc.uploaded">
                        <span class="font-medium text-onas-ui-text-accent truncate max-w-[200px]"><bdi>{{ doc.name }}</bdi></span>
                        <span>•</span>
                        <span><bdi>{{ formatBytes(doc.size) }}</bdi></span>
                        <span *ngIf="doc.dateCreation">• <span dir="ltr">{{ doc.dateCreation }}</span></span>
                      </div>
                      <div class="mt-1">
                        <span *ngIf="doc.uploaded" class="inline-flex items-center gap-1 text-[9px] text-emerald-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-check-circle"></i> {{ 'gestion_branchements.doc_depose' | translate }}
                        </span>
                        <span *ngIf="!doc.uploaded" class="inline-flex items-center gap-1 text-[9px] text-amber-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-exclamation-triangle"></i> {{ 'gestion_branchements.doc_non_fourni' | translate }}
                        </span>
                      </div>
                    </div>
                  </div>
                  <div class="flex items-center gap-3 self-end md:self-center" *ngIf="doc.uploaded">
                    <button type="button" pButton [icon]="previewingDocumentId() === doc.documentId ? 'pi pi-spin pi-spinner' : 'pi pi-eye'" [label]="isAr() ? 'معاينة' : 'Consulter'" class="p-button-outlined p-button-sm rounded-xl font-bold" [class.opacity-60]="previewingDocumentId() === doc.documentId" [disabled]="previewingDocumentId() === doc.documentId" (click)="previewDocument(doc); $event.stopPropagation()"></button>
                    <button type="button" pButton [icon]="downloadingDocumentId() === doc.documentId ? 'pi pi-spin pi-spinner' : 'pi pi-download'" [label]="isAr() ? 'تحميل' : 'Télécharger'" class="p-button-primary p-button-sm rounded-xl font-bold" [class.opacity-60]="downloadingDocumentId() === doc.documentId" [disabled]="downloadingDocumentId() === doc.documentId" (click)="downloadDocument(doc); $event.stopPropagation()"></button>
                  </div>
                </div>
                <div *ngIf="piecesJointesInitiales.length === 0" class="text-xs text-onas-text-muted italic py-2">
                  {{ isAr() ? 'لا توجد وثائق أولية.' : 'Aucun document initial.' }}
                </div>
              </div>
            </div>

            <!-- Section B: Documents After Survey -->
            <div *ngIf="piecesJointesAfterSurvey.length > 0">
              <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-2 mb-3">
                <h3 class="text-xs font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2">
                  <i class="pi pi-map text-teal-600"></i>
                  {{ 'gestion_branchements.documents.after_survey' | translate }}
                </h3>
                <p-tag *ngIf="demande()?.statutVoirie && demande()?.statutVoirie !== 'NON_REQUISE'"
                       [value]="getVoirieBadgeLabel(demande()?.statutVoirie)"
                       [severity]="getVoirieBadgeSeverity(demande()?.statutVoirie)"
                       styleClass="text-[10px] font-bold">
                </p-tag>
              </div>
              <div class="flex flex-col gap-3">
                <div *ngFor="let doc of piecesJointesAfterSurvey" class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/20 gap-4 text-xs">
                  <div class="flex items-start gap-3 min-w-0">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover text-onas-ui-text-accent flex items-center justify-center flex-shrink-0">
                      <i class="pi" [ngClass]="getFileIconClass(doc.mimeType)"></i>
                    </div>
                    <div class="flex flex-col min-w-0">
                      <span class="font-bold text-onas-text-title text-sm truncate">
                        {{ isAr() ? (doc.libelleAr || doc.libelle) : doc.libelle }}
                      </span>
                      <div class="flex flex-wrap items-center gap-2 text-onas-text-muted mt-1" *ngIf="doc.uploaded">
                        <span class="font-medium text-onas-ui-text-accent truncate max-w-[200px]"><bdi>{{ doc.name }}</bdi></span>
                        <span>•</span>
                        <span><bdi>{{ formatBytes(doc.size) }}</bdi></span>
                        <span *ngIf="doc.dateCreation">• <span dir="ltr">{{ doc.dateCreation }}</span></span>
                      </div>
                      <div class="mt-1">
                        <span *ngIf="doc.uploaded" class="inline-flex items-center gap-1 text-[9px] text-emerald-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-check-circle"></i> {{ 'gestion_branchements.doc_depose' | translate }}
                        </span>
                        <span *ngIf="!doc.uploaded && isAfterSurveyStageActive" class="inline-flex items-center gap-1 text-[9px] text-amber-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-exclamation-triangle"></i> {{ 'gestion_branchements.doc_non_fourni' | translate }}
                        </span>
                        <span *ngIf="!doc.uploaded && !isAfterSurveyStageActive" class="inline-flex items-center gap-1 text-[9px] text-slate-400 dark:text-slate-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-clock"></i> {{ 'gestion_branchements.doc_requis_ulterieurement' | translate }}
                        </span>
                      </div>
                    </div>
                  </div>
                  <div class="flex flex-wrap items-center gap-2.5 self-end md:self-center">
                    <ng-container *ngIf="doc.uploaded">
                      <button type="button" pButton [icon]="previewingDocumentId() === doc.documentId ? 'pi pi-spin pi-spinner' : 'pi pi-eye'" [label]="isAr() ? 'معاينة' : 'Consulter'" class="p-button-outlined p-button-sm rounded-xl font-bold" [class.opacity-60]="previewingDocumentId() === doc.documentId" [disabled]="previewingDocumentId() === doc.documentId" (click)="previewDocument(doc); $event.stopPropagation()"></button>
                      <button type="button" pButton [icon]="downloadingDocumentId() === doc.documentId ? 'pi pi-spin pi-spinner' : 'pi pi-download'" [label]="isAr() ? 'تحميل' : 'Télécharger'" class="p-button-primary p-button-sm rounded-xl font-bold" [class.opacity-60]="downloadingDocumentId() === doc.documentId" [disabled]="downloadingDocumentId() === doc.documentId" (click)="downloadDocument(doc); $event.stopPropagation()"></button>
                    </ng-container>
                    <ng-container *ngIf="doc.code === 'DEMANDE_VOIRIE' && demande()?.statutVoirie === 'SOUMISE'">
                      <button type="button" pButton icon="pi pi-check" [label]="isAr() ? 'مصادقة' : 'Valider'" class="p-button-success p-button-sm rounded-xl font-bold" [disabled]="isSubmittingVoirie()" (click)="onValiderVoirie(); $event.stopPropagation()"></button>
                      <button type="button" pButton icon="pi pi-times" [label]="isAr() ? 'رفض' : 'Refuser'" class="p-button-danger p-button-outlined p-button-sm rounded-xl font-bold" [disabled]="isSubmittingVoirie()" (click)="openRefuserVoirieDialog(); $event.stopPropagation()"></button>
                    </ng-container>
                  </div>
                </div>
              </div>
            </div>

            <!-- Section C: Complementary Documents -->
            <div *ngIf="piecesJointesComplementaires.length > 0">
              <h3 class="text-xs font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2 mb-3">
                <i class="pi pi-exclamation-circle text-amber-500"></i>
                {{ 'gestion_branchements.documents.complement' | translate }}
              </h3>
              <div class="flex flex-col gap-3">
                <div *ngFor="let doc of piecesJointesComplementaires" class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-amber-200 dark:border-amber-900 bg-amber-50/20 dark:bg-amber-950/5 gap-4 text-xs">
                  <div class="flex items-start gap-3 min-w-0">
                    <div class="w-8 h-8 rounded-lg bg-amber-100 dark:bg-amber-950/30 text-amber-600 dark:text-amber-400 flex items-center justify-center flex-shrink-0">
                      <i class="pi" [ngClass]="getFileIconClass(doc.mimeType)"></i>
                    </div>
                    <div class="flex flex-col min-w-0">
                      <span class="font-bold text-onas-text-title text-sm truncate">
                        {{ isAr() ? (doc.libelleAr || doc.libelle) : doc.libelle }}
                        <span *ngIf="doc.required" class="text-red-500">*</span>
                      </span>
                      <div class="flex flex-wrap items-center gap-2 text-onas-text-muted mt-1" *ngIf="doc.uploaded">
                        <span class="font-medium text-onas-ui-text-accent truncate max-w-[200px]"><bdi>{{ doc.name }}</bdi></span>
                        <span>•</span>
                        <span><bdi>{{ formatBytes(doc.size) }}</bdi></span>
                        <span *ngIf="doc.dateCreation">• <span dir="ltr">{{ doc.dateCreation }}</span></span>
                      </div>
                      <div class="mt-1 flex gap-2">
                        <span *ngIf="doc.uploaded" class="inline-flex items-center gap-1 text-[9px] text-emerald-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-check-circle"></i> {{ 'gestion_branchements.doc_depose' | translate }}
                        </span>
                        <span *ngIf="!doc.uploaded" class="inline-flex items-center gap-1 text-[9px] text-amber-500 font-bold uppercase tracking-wider">
                          <i class="pi pi-clock"></i> {{ 'gestion_branchements.doc_en_attente' | translate }}
                        </span>
                        <span class="inline-flex items-center gap-1 text-[9px] text-slate-500 font-bold uppercase tracking-wider">
                          {{ doc.required ? ('gestion_branchements.doc_obligatoire' | translate) : ('gestion_branchements.doc_facultatif' | translate) }}
                        </span>
                      </div>
                    </div>
                  </div>
                  <div class="flex items-center gap-3 self-end md:self-center" *ngIf="doc.uploaded">
                    <button type="button" pButton [icon]="previewingDocumentId() === doc.documentId ? 'pi pi-spin pi-spinner' : 'pi pi-eye'" [label]="isAr() ? 'معاينة' : 'Consulter'" class="p-button-outlined p-button-sm rounded-xl font-bold" [class.opacity-60]="previewingDocumentId() === doc.documentId" [disabled]="previewingDocumentId() === doc.documentId" (click)="previewDocument(doc); $event.stopPropagation()"></button>
                    <button type="button" pButton [icon]="downloadingDocumentId() === doc.documentId ? 'pi pi-spin pi-spinner' : 'pi pi-download'" [label]="isAr() ? 'تحميل' : 'Télécharger'" class="p-button-primary p-button-sm rounded-xl font-bold" [class.opacity-60]="downloadingDocumentId() === doc.documentId" [disabled]="downloadingDocumentId() === doc.documentId" (click)="downloadDocument(doc); $event.stopPropagation()"></button>
                  </div>
                </div>
              </div>
            </div>
          </div>

          <!-- 4b. Devis de branchement -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start" *ngIf="devisList().length > 0 || demande()?.numeroPrestationSic">
            <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-2">
              <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2">
                <i class="pi pi-calculator text-onas-primary"></i>
                {{ 'gestion_branchements.sec_devis' | translate }}
              </h3>
              <span class="text-[11px] text-onas-text-muted font-semibold" *ngIf="devisList().length > 0">
                {{ devisList().length }} {{ (devisList().length > 1 ? ('gestion_branchements.devis_synchronises' | translate) : ('gestion_branchements.devis_synchronise' | translate)) }}
              </span>
            </div>

            <!-- Loading or empty -->
            <div *ngIf="loadingDevis()" class="py-4 flex items-center justify-center gap-2 text-xs text-onas-text-muted">
              <i class="pi pi-spin pi-spinner"></i>
              <span>{{ isAr() ? 'جاري تحميل التقديرات...' : 'Chargement des devis...' }}</span>
            </div>

            <div *ngIf="!loadingDevis() && devisList().length === 0" class="text-xs text-onas-text-muted italic py-2">
              {{ isAr() ? 'لا يوجد أي تقدير متزامن لهذا المطلب.' : 'Aucun devis synchronisé pour cette demande.' }}
            </div>

            <!-- Devis Cards / List -->
            <div class="flex flex-col gap-3" *ngIf="!loadingDevis() && devisList().length > 0">
              <div *ngFor="let devis of devisList()" class="flex flex-col p-4 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/20 gap-3 text-xs"
                   [class.border-emerald-300]="devis.validatedByOffice"
                   [class.border-red-200]="devis.isExpired && !devis.validatedByOffice">
                
                <div class="flex flex-col sm:flex-row sm:items-center justify-between gap-2 border-b border-onas-border-subtle/30 pb-2">
                  <div class="flex items-center gap-2">
                    <span class="font-bold text-onas-text-title text-sm">
                      {{ devis.typeDevis === 'FULL_WORKS' ? (isAr() ? 'أشغال الربط الكاملة' : 'Branchement et Travaux') : (devis.typeDevis === 'TECHNICAL_SUPPORT' ? (isAr() ? 'المراقبة والمتابعة الفنية' : 'Surveillance et Contrôle') : (devis.libelleDevisSic || devis.typeDevis)) }}
                    </span>
                    <span class="text-onas-text-muted select-all font-mono font-semibold"><bdi>({{ devis.referenceDevis }})</bdi></span>
                  </div>

                  <!-- Status Tag -->
                  <div>
                    <span *ngIf="devis.validatedByOffice" class="inline-flex items-center gap-1 text-[10px] px-2.5 py-0.5 rounded-full font-bold bg-emerald-50 text-emerald-600 border border-emerald-200 dark:bg-emerald-950/30 dark:text-emerald-400 dark:border-emerald-800">
                      <i class="pi pi-check-circle"></i> {{ isAr() ? 'معتمد من الإدارة' : 'Validé par le bureau' }}
                    </span>
                    <span *ngIf="devis.isExpired && !devis.validatedByOffice" class="inline-flex items-center gap-1 text-[10px] px-2.5 py-0.5 rounded-full font-bold bg-red-50 text-red-600 border border-red-200 dark:bg-red-950/30 dark:text-red-400 dark:border-red-800">
                      <i class="pi pi-clock"></i> {{ isAr() ? 'منتهي الصلاحية' : 'Expiré' }}
                    </span>
                    <span *ngIf="!devis.isExpired && !devis.validatedByOffice && devis.isActive" class="inline-flex items-center gap-1 text-[10px] px-2.5 py-0.5 rounded-full font-bold bg-sky-50 text-sky-600 border border-sky-200 dark:bg-sky-950/30 dark:text-sky-400 dark:border-sky-800">
                      <i class="pi pi-check"></i> {{ isAr() ? 'صالح' : 'Valide' }}
                    </span>
                    <span *ngIf="!devis.isActive" class="inline-flex items-center gap-1 text-[10px] px-2.5 py-0.5 rounded-full font-bold bg-slate-100 text-slate-500 border border-slate-200 dark:bg-zinc-800 dark:text-zinc-400 dark:border-zinc-700">
                      <i class="pi pi-ban"></i> {{ isAr() ? 'مستبدل / غير نشط' : 'Remplacé / Inactif' }}
                    </span>
                  </div>
                </div>

                <div class="grid grid-cols-2 sm:grid-cols-4 gap-3 py-1">
                  <div class="flex flex-col gap-0.5">
                    <span class="text-onas-text-muted text-[11px]">{{ isAr() ? 'المبلغ مع الأداءات' : 'Montant TTC' }}</span>
                    <span class="font-extrabold text-sm text-[#09549e] dark:text-sky-400"><bdi>{{ devis.montant | number:'1.3-3' }} {{ devis.devise }}</bdi></span>
                  </div>
                  <div class="flex flex-col gap-0.5">
                    <span class="text-onas-text-muted text-[11px]">{{ isAr() ? 'تاريخ الإصدار' : 'Émis le' }}</span>
                    <span class="font-medium text-onas-text-body"><span dir="ltr">{{ devis.dateDevis | date:'dd/MM/yyyy' }}</span></span>
                  </div>
                  <div class="flex flex-col gap-0.5">
                    <span class="text-onas-text-muted text-[11px]">{{ isAr() ? 'تاريخ انتهاء الصلاحية' : 'Date expiration' }}</span>
                    <span class="font-medium text-onas-text-body" [class.text-red-500]="devis.isExpired"><span dir="ltr">{{ devis.dateExpiration | date:'dd/MM/yyyy' }}</span></span>
                  </div>
                  <div class="flex flex-col gap-0.5" *ngIf="devis.validatedByOffice">
                    <span class="text-onas-text-muted text-[11px]">{{ isAr() ? 'تاريخ اعتماد الإدارة' : 'Validé bureau le' }}</span>
                    <span class="font-medium text-emerald-600"><span dir="ltr">{{ devis.dateValidationOffice | date:'dd/MM/yyyy HH:mm' }}</span></span>
                  </div>
                </div>

                <!-- Action Buttons -->
                <div class="flex flex-wrap items-center justify-end gap-2 pt-2 border-t border-onas-border-subtle/30">
                  <button 
                    *ngIf="devis.hasPdf"
                    type="button" 
                    pButton 
                    [icon]="downloadingDevisId() === devis.id ? 'pi pi-spin pi-spinner' : 'pi pi-file-pdf'" 
                    [label]="isAr() ? 'معاينة PDF' : 'Consulter le PDF'" 
                    class="p-button-outlined p-button-sm rounded-xl font-bold" 
                    [disabled]="downloadingDevisId() === devis.id" 
                    (click)="previewDevisPdf(devis)">
                  </button>

                  <button 
                    *ngIf="devis.canValidateByOffice"
                    type="button" 
                    pButton 
                    [icon]="validatingDevisId() === devis.id ? 'pi pi-spin pi-spinner' : 'pi pi-verified'" 
                    [label]="isAr() ? 'اعتماد استثنائي لهذا التقدير' : 'Valider exceptionnellement ce devis'" 
                    class="p-button-warning p-button-sm rounded-xl font-bold" 
                    [disabled]="validatingDevisId() === devis.id" 
                    (click)="onValiderDevisBureau(devis)">
                  </button>
                </div>
              </div>
            </div>
          </div>

          <!-- 4c. Facilité de paiement -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-5 text-start"
               *ngIf="facilityPayment() && facilityPayment()?.paymentMethod === 'Facility'">
            
            <!-- Section Header -->
            <div class="flex flex-col sm:flex-row sm:items-center justify-between border-b border-onas-border-subtle/30 pb-3 gap-2">
              <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2">
                <i class="pi pi-credit-card text-onas-primary text-sm"></i>
                {{ 'gestion_branchements.facility.title' | translate }}
              </h3>
              
              <!-- Validated Status Tag -->
              <div>
                <span class="inline-flex items-center gap-1.5 text-[11px] px-3 py-1 rounded-full font-bold bg-emerald-50 text-emerald-700 border border-emerald-200 dark:bg-emerald-950/40 dark:text-emerald-400 dark:border-emerald-800">
                  <i class="pi pi-check-circle"></i>
                  {{ 'gestion_branchements.facility.status_validated' | translate }}
                </span>
              </div>
            </div>

            <!-- Financial Values Grid -->
            <div class="grid grid-cols-2 sm:grid-cols-4 gap-4 text-xs">
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.mode_label' | translate }}</span>
                <span class="font-bold text-onas-text-body">{{ 'gestion_branchements.facility.mode_value' | translate }}</span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.total_quote_amount' | translate }}</span>
                <span class="font-extrabold text-sm text-[#09549e] dark:text-sky-400">
                  <bdi>{{ facilityPayment()!.totalAmount | number:'1.3-3' }} {{ 'gestion_branchements.facility.currency' | translate }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.first_payment' | translate }}</span>
                <span class="font-bold text-emerald-600 dark:text-emerald-400">
                  <bdi>{{ facilityPayment()!.firstPaymentAmount | number:'1.3-3' }} {{ 'gestion_branchements.facility.currency' | translate }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.credit_amount' | translate }}</span>
                <span class="font-semibold text-onas-text-body">
                  <bdi>{{ facilityPayment()!.creditAmount | number:'1.3-3' }} {{ 'gestion_branchements.facility.currency' | translate }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.capital_amount' | translate }}</span>
                <span class="font-semibold text-onas-text-body">
                  <bdi>{{ facilityPayment()!.capitalAmount | number:'1.3-3' }} {{ 'gestion_branchements.facility.currency' | translate }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.interest_amount' | translate }}</span>
                <span class="font-semibold text-onas-text-body">
                  <bdi>{{ facilityPayment()!.interestAmount | number:'1.3-3' }} {{ 'gestion_branchements.facility.currency' | translate }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.duration' | translate }}</span>
                <span class="font-bold text-onas-text-body">
                  <bdi>{{ formatFacilityDuration(facilityPayment()!.durationYears) }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.installment_count' | translate }}</span>
                <span class="font-bold text-onas-text-body">
                  <bdi>{{ facilityPayment()!.installmentCount }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.installment_amount' | translate }}</span>
                <span class="font-extrabold text-sm text-[#09549e] dark:text-sky-400">
                  <bdi>{{ (facilityPayment()!.installmentAmount || 0) | number:'1.3-3' }} {{ 'gestion_branchements.facility.currency' | translate }}</bdi>
                </span>
              </div>

              <div class="flex flex-col gap-0.5" *ngIf="facilityPayment()!.validatedAt">
                <span class="text-onas-text-muted text-[11px] font-medium">{{ 'gestion_branchements.facility.validation_date' | translate }}</span>
                <span class="font-medium text-onas-text-body">
                  <span dir="ltr">{{ facilityPayment()!.validatedAt | date:'dd/MM/yyyy HH:mm' }}</span>
                </span>
              </div>
            </div>

            <!-- Sub-section: Lettre d'engagement signée -->
            <div class="mt-2 pt-4 border-t border-onas-border-subtle/30 flex flex-col gap-3">
              <span class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2">
                <i class="pi pi-file-pdf text-red-500"></i>
                {{ 'gestion_branchements.facility.signed_commitment' | translate }}
              </span>

              <!-- Document available -->
              <div *ngIf="facilityPayment()!.commitmentDocument && facilityPayment()!.commitmentDocument?.isAvailable"
                   class="flex flex-col md:flex-row md:items-center justify-between p-4 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/20 gap-4 text-xs">
                
                <div class="flex items-center gap-3 min-w-0">
                  <div class="w-10 h-10 rounded-xl bg-red-50 dark:bg-red-950/30 text-red-500 flex items-center justify-center shrink-0 border border-red-200 dark:border-red-900/40">
                    <i class="pi pi-file-pdf text-xl"></i>
                  </div>
                  <div class="flex flex-col gap-1 min-w-0">
                    <span class="font-bold text-onas-text-title truncate select-all">
                      <bdi>{{ facilityPayment()!.commitmentDocument?.fileName || 'Engagement_Paiement.pdf' }}</bdi>
                    </span>
                    <div class="flex flex-wrap items-center gap-2 text-[11px] text-onas-text-muted">
                      <span *ngIf="facilityPayment()!.commitmentDocument?.size">
                        {{ formatFileSize(facilityPayment()!.commitmentDocument?.size) }}
                      </span>
                      <span *ngIf="facilityPayment()!.commitmentDocument?.size && facilityPayment()!.commitmentDocument?.uploadedAt">•</span>
                      <span *ngIf="facilityPayment()!.commitmentDocument?.uploadedAt">
                        {{ 'gestion_branchements.facility.deposit_date' | translate }}: <span dir="ltr">{{ facilityPayment()!.commitmentDocument?.uploadedAt | date:'dd/MM/yyyy HH:mm' }}</span>
                      </span>
                      <span class="inline-flex items-center gap-1 text-[10px] px-2 py-0.5 rounded font-semibold bg-emerald-50 text-emerald-600 border border-emerald-200 dark:bg-emerald-950/30 dark:text-emerald-400 dark:border-emerald-800">
                        <i class="pi pi-check"></i> {{ 'gestion_branchements.facility.document_available' | translate }}
                      </span>
                    </div>
                  </div>
                </div>

                <!-- Actions: Consulter & Télécharger (READ ONLY) -->
                <div class="flex items-center gap-2 shrink-0 self-end md:self-center">
                  <button 
                    type="button" 
                    pButton 
                    [icon]="previewingCommitment() ? 'pi pi-spin pi-spinner' : 'pi pi-eye'" 
                    [label]="'gestion_branchements.facility.view_document' | translate" 
                    class="p-button-outlined p-button-sm rounded-xl font-bold" 
                    [disabled]="previewingCommitment()" 
                    (click)="previewFacilityCommitment()">
                  </button>
                  <button 
                    type="button" 
                    pButton 
                    [icon]="downloadingCommitment() ? 'pi pi-spin pi-spinner' : 'pi pi-download'" 
                    [label]="'gestion_branchements.facility.download_document' | translate" 
                    class="p-button-outlined p-button-sm rounded-xl font-bold" 
                    [disabled]="downloadingCommitment()" 
                    (click)="downloadFacilityCommitment()">
                  </button>
                </div>
              </div>

              <!-- Document unavailable / missing file -->
              <div *ngIf="!facilityPayment()!.commitmentDocument || !facilityPayment()!.commitmentDocument?.isAvailable"
                   class="p-4 rounded-xl border border-amber-200 dark:border-amber-900 bg-amber-50/40 dark:bg-amber-950/20 text-xs flex items-center gap-3">
                <i class="pi pi-exclamation-triangle text-amber-500 text-base shrink-0"></i>
                <span class="text-amber-800 dark:text-amber-300 font-medium">
                  {{ 'gestion_branchements.facility.document_unavailable' | translate }}
                </span>
              </div>
            </div>
          </div>

          <!-- 5. Historique du dossier -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start">
            <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2">
              <i class="pi pi-history text-onas-primary"></i>
              {{ 'gestion_branchements.sec_history' | translate }}
            </h3>
            
            <!-- Timeline flow -->
            <div class="flex flex-col gap-6 py-2 text-xs relative"
                 [ngClass]="isAr() ? 'pr-4 border-r mr-3 border-slate-200 dark:border-zinc-800' : 'pl-4 border-l ml-3 border-slate-200 dark:border-zinc-800'">
              
              <!-- Event 1: Creation -->
              <div class="relative" [ngClass]="isAr() ? 'pr-6' : 'pl-6'" *ngIf="demande()!.dateDepot">
                <!-- Dot marker -->
                <span class="absolute top-1.5 w-2.5 h-2.5 rounded-full bg-slate-400 ring-4 ring-slate-100 dark:ring-zinc-800"
                      [ngClass]="isAr() ? 'right-0 translate-x-[21px]' : 'left-0 -translate-x-[11px]'"></span>
                <span class="text-onas-text-muted font-semibold block">
                  <span dir="ltr" class="inline-block">{{ demande()!.dateDepot }}</span>
                </span>
                <span class="font-bold text-onas-text-title">{{ 'gestion_branchements.history_creation_title' | translate }}</span>
                <span class="text-[10px] text-onas-text-muted block mt-0.5">{{ 'gestion_branchements.history_creation_status' | translate }}</span>
              </div>

              <!-- Loop over DB Historique -->
              <ng-container *ngIf="demande()?.historique?.length">
                <div class="relative" [ngClass]="isAr() ? 'pr-6' : 'pl-6'" *ngFor="let event of demande()!.historique">
                  <!-- Dot markers based on action -->
                  <span class="absolute top-1.5 w-2.5 h-2.5 rounded-full ring-4 ring-slate-100 dark:ring-zinc-800"
                        [ngClass]="{
                          'right-0 translate-x-[21px]': isAr(),
                          'left-0 -translate-x-[11px]': !isAr(),
                          'bg-emerald-500 ring-emerald-100': event.action === 'Validation' || event.action === 'DevisValidatedByOffice' || event.action === 'VoirieValidated',
                          'bg-red-500 ring-red-100': event.action === 'Rejet' || event.action === 'VoirieRejected',
                          'bg-sky-500 ring-sky-100': event.action === 'Complement' || event.action === 'VoirieUploaded',
                          'bg-indigo-500 ring-indigo-100': event.action === 'Transfert',
                          'bg-slate-400 ring-slate-100': event.action === 'Creation',
                          'bg-amber-500 ring-amber-100': event.action === 'CorrectionPrestationSic' || event.action === 'VoirieRequested'
                        }">
                  </span>
                  
                  <span class="text-onas-text-muted font-semibold block">
                    <span dir="ltr" class="inline-block">{{ event.dateAction | date: 'dd/MM/yyyy HH:mm:ss' }}</span>
                  </span>
                  
                  <span class="font-bold text-onas-text-title block">
                    <span *ngIf="event.action === 'Validation'" class="text-emerald-500">{{ 'gestion_branchements.history_validation' | translate }}</span>
                    <span *ngIf="event.action === 'DevisValidatedByOffice'" class="text-emerald-500">{{ 'gestion_branchements.history_devis_validated' | translate }}</span>
                    <span *ngIf="event.action === 'Rejet'" class="text-red-500">{{ 'gestion_branchements.history_rejet' | translate }}</span>
                    <span *ngIf="event.action === 'Complement'" class="text-sky-500">{{ 'gestion_branchements.history_complement' | translate }}</span>
                    <span *ngIf="event.action === 'Transfert'" class="text-indigo-500">{{ 'gestion_branchements.history_transfert' | translate }}</span>
                    <span *ngIf="event.action === 'Creation'">{{ 'gestion_branchements.history_creation' | translate }}</span>
                    <span *ngIf="event.action === 'CorrectionPrestationSic'" class="text-amber-500">{{ 'gestion_branchements.history_sic_correction' | translate }}</span>
                    <span *ngIf="event.action === 'VoirieRequested'" class="text-amber-500">{{ 'gestion_branchements.history_voirie_requested' | translate }}</span>
                    <span *ngIf="event.action === 'VoirieUploaded'" class="text-sky-500">{{ 'gestion_branchements.history_voirie_uploaded' | translate }}</span>
                    <span *ngIf="event.action === 'VoirieValidated'" class="text-emerald-500">{{ 'gestion_branchements.history_voirie_validated' | translate }}</span>
                    <span *ngIf="event.action === 'VoirieRejected'" class="text-red-500">{{ 'gestion_branchements.history_voirie_rejected' | translate }}</span>
                  </span>

                  <!-- Operator display -->
                  <span class="text-[10px] text-onas-text-muted block mt-0.5" *ngIf="event.operatorDisplayName || event.operatorLogin">
                    {{ 'gestion_branchements.history_by' | translate }}<bdi class="font-semibold">{{ event.operatorDisplayName || event.operatorLogin }}</bdi>
                  </span>

                  <!-- Previous -> New status -->
                  <span class="text-[10px] text-onas-text-muted block" *ngIf="event.statutPrecedent && event.statutNouveau">
                    {{ 'gestion_branchements.history_transition' | translate }}<bdi>{{ getStatusLabel(event.statutPrecedent) || event.statutPrecedent }}</bdi> &rarr; <bdi>{{ getStatusLabel(event.statutNouveau) || event.statutNouveau }}</bdi>
                  </span>

                  <!-- Comment -->
                  <div class="text-[10px] block mt-1 p-2 bg-slate-50 dark:bg-zinc-800/30 rounded-lg border border-onas-border-subtle/30" *ngIf="event.commentaire || event.commentaireInterne">
                    <div *ngIf="event.commentaire">{{ event.commentaire }}</div>
                    <div *ngIf="event.commentaireInterne" class="mt-1 pt-1 border-t border-dashed border-onas-border-subtle/50 text-amber-600 dark:text-amber-400">
                      <span class="font-bold">{{ 'gestion_branchements.history_internal_comment' | translate }}</span> {{ event.commentaireInterne }}
                    </div>
                  </div>
                </div>
              </ng-container>
            </div>
          </div>

          <!-- 6. Traitement du dossier (Boutons Actions) -->
          <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm flex flex-col gap-4 text-start">
            <h3 class="text-xs font-bold text-onas-text-title uppercase tracking-wider flex items-center gap-2 border-b border-onas-border-subtle/30 pb-2">
              <i class="pi pi-cog text-onas-primary"></i>
              {{ 'gestion_branchements.sec_treatment' | translate }}
            </h3>

            <!-- Terminal status message -->
            <div *ngIf="isStatus(demande()?.statut, 'validee')" class="flex items-center gap-3 p-4 rounded-xl bg-emerald-50 dark:bg-emerald-950/20 text-emerald-500 border border-emerald-100 dark:border-emerald-900/50">
              <i class="pi pi-check-circle text-base"></i>
              <span class="text-xs font-bold">{{ 'gestion_branchements.dossier_valide_msg' | translate }}<bdi>{{ demande()!.numeroPrestationSic || '-' }}</bdi></span>
            </div>

            <div *ngIf="isStatus(demande()?.statut, 'rejetee')" class="flex items-center gap-3 p-4 rounded-xl bg-red-50 dark:bg-red-950/20 text-red-500 border border-red-100 dark:border-red-900/50">
              <i class="pi pi-times-circle text-base"></i>
              <span class="text-xs font-bold">{{ 'gestion_branchements.dossier_rejete_msg' | translate }}<bdi>{{ demande()!.motifRejet || '-' }}</bdi></span>
            </div>

            <!-- Pending actions -->
            <div *ngIf="isStatus(demande()?.statut, 'en_cours') || isStatus(demande()?.statut, 'attente_complement')" class="flex flex-wrap items-center gap-3">
              
              <!-- Validation -->
              <p-button 
                [label]="'gestion_branchements.btn_valider' | translate" 
                icon="pi pi-check" 
                severity="success"
                [disabled]="processing()"
                (onClick)="openValidationDialog()"
                styleClass="rounded-xl font-bold text-xs py-3 px-5 hover:shadow-md">
              </p-button>

              <!-- Complement -->
              <p-button 
                [label]="'gestion_branchements.btn_complement' | translate" 
                icon="pi pi-exclamation-triangle" 
                severity="warn"
                [disabled]="processing()"
                (onClick)="openComplementDialog()"
                styleClass="rounded-xl font-bold text-xs py-3 px-5 border border-amber-500/20 hover:bg-amber-500/5">
              </p-button>

              <!-- Reject -->
              <p-button 
                [label]="'gestion_branchements.btn_rejeter' | translate" 
                icon="pi pi-times" 
                severity="danger"
                [disabled]="processing()"
                (onClick)="openRejectDialog()"
                styleClass="rounded-xl font-bold text-xs py-3 px-5 border border-red-500/20 hover:bg-red-500/5">
              </p-button>

              <!-- Transfer Arrondissement -->
              <p-button 
                [label]="'gestion_branchements.btn_transferer' | translate" 
                icon="pi pi-arrow-right-arrow-left" 
                [text]="true"
                severity="secondary" 
                [disabled]="processing()"
                (onClick)="openTransferDialog()"
                styleClass="rounded-xl font-bold text-xs py-3 px-5 border border-onas-border-card hover:bg-onas-ui-hover ml-auto rtl:mr-auto rtl:ml-0">
              </p-button>
            </div>

            <!-- Voirie Workflow Card when etat is 3 (or voirie already requested) -->
            <div *ngIf="canManageVoirie()" class="mt-2 pt-4 border-t border-dashed border-onas-border-subtle/30 flex flex-col gap-3">
              <div class="flex items-center justify-between">
                <span class="text-xs font-bold text-onas-text-title flex items-center gap-1.5">
                  <i class="pi pi-compass text-teal-600"></i>
                  {{ 'gestion_branchements.sec_voirie' | translate }}
                </span>
                <p-tag [value]="getVoirieBadgeLabel(demande()?.statutVoirie)"
                       [severity]="getVoirieBadgeSeverity(demande()?.statutVoirie)"
                       styleClass="text-[10px] font-bold">
                </p-tag>
              </div>

              <!-- State A: Voirie not requested yet -->
              <div *ngIf="canRequestVoirie()" class="flex flex-wrap items-center gap-3">
                <p-button 
                  [label]="'gestion_branchements.btn_demander_voirie' | translate" 
                  icon="pi pi-map" 
                  severity="info"
                  [disabled]="isSubmittingVoirie() || processing()"
                  (onClick)="onDemanderVoirie()"
                  styleClass="rounded-xl font-bold text-xs py-2.5 px-4 border border-sky-500/20 hover:bg-sky-500/5">
                </p-button>
              </div>

              <!-- State B: Voirie requested, awaiting citizen deposit -->
              <div *ngIf="demande()?.statutVoirie === 'REQUISE'" class="flex flex-col gap-2 p-3 rounded-xl bg-amber-50/50 dark:bg-amber-950/20 border border-amber-200 dark:border-amber-900/40 text-xs">
                <div class="flex items-center gap-2 text-amber-700 dark:text-amber-300 font-semibold">
                  <i class="pi pi-clock"></i>
                  <span>{{ 'gestion_branchements.voirie_requise' | translate }}</span>
                  <span *ngIf="demande()?.dateDemandeVoirie" class="text-[11px] text-onas-text-muted">({{ demande()?.dateDemandeVoirie }})</span>
                </div>
              </div>

              <!-- State C: Voirie submitted by citizen, awaiting admin review -->
              <div *ngIf="demande()?.statutVoirie === 'SOUMISE'" class="flex flex-col gap-3 p-3 rounded-xl bg-sky-50/50 dark:bg-sky-950/20 border border-sky-200 dark:border-sky-900/40 text-xs">
                <div class="flex items-center gap-2 text-sky-700 dark:text-sky-300 font-semibold">
                  <i class="pi pi-inbox"></i>
                  <span>{{ 'gestion_branchements.voirie_soumise' | translate }}</span>
                </div>
                <div class="flex flex-wrap items-center gap-2">
                  <p-button 
                    [label]="'gestion_branchements.btn_valider_voirie' | translate" 
                    icon="pi pi-check" 
                    severity="success"
                    [disabled]="isSubmittingVoirie() || processing()"
                    (onClick)="onValiderVoirie()"
                    styleClass="rounded-xl font-bold text-xs py-2 px-4">
                  </p-button>
                  <p-button 
                    [label]="'gestion_branchements.btn_refuser_voirie' | translate" 
                    icon="pi pi-times" 
                    severity="danger"
                    [outlined]="true"
                    [disabled]="isSubmittingVoirie() || processing()"
                    (onClick)="openRefuserVoirieDialog()"
                    styleClass="rounded-xl font-bold text-xs py-2 px-4">
                  </p-button>
                </div>
              </div>

              <!-- State D: Voirie validated -->
              <div *ngIf="demande()?.statutVoirie === 'VALIDEE'" class="flex items-center gap-2 p-3 rounded-xl bg-emerald-50/50 dark:bg-emerald-950/20 border border-emerald-200 dark:border-emerald-900/40 text-xs text-emerald-700 dark:text-emerald-300 font-semibold">
                <i class="pi pi-check-circle"></i>
                <span>{{ 'gestion_branchements.voirie_validee' | translate }}</span>
                <span *ngIf="demande()?.dateValidationVoirie" class="text-[11px] text-onas-text-muted">({{ demande()?.dateValidationVoirie }})</span>
              </div>

              <!-- State E: Voirie refused -->
              <div *ngIf="demande()?.statutVoirie === 'REFUSEE'" class="flex flex-col gap-2 p-3 rounded-xl bg-rose-50/50 dark:bg-rose-950/20 border border-rose-200 dark:border-rose-900/40 text-xs">
                <div class="flex items-center gap-2 text-rose-700 dark:text-rose-300 font-semibold">
                  <i class="pi pi-times-circle"></i>
                  <span>{{ 'gestion_branchements.voirie_refusee' | translate }}</span>
                </div>
                <div *ngIf="demande()?.motifRejetVoirie" class="text-rose-800 dark:text-rose-200 text-[11px]">
                  <span class="font-bold">{{ isAr() ? 'السبب: ' : 'Motif : ' }}</span>{{ demande()?.motifRejetVoirie }}
                </div>
              </div>
            </div>

            <!-- Communication/Notification Action -->
            <div *ngIf="demande()?.demandeur" class="flex flex-wrap items-center gap-3 mt-2 pt-2 border-t border-dashed border-onas-border-subtle/30">
              <p-button 
                [label]="'gestion_branchements.btn_notifier_usager' | translate" 
                icon="pi pi-bell" 
                severity="primary"
                [outlined]="true"
                [disabled]="processing()"
                (onClick)="openCommunicationDialog()"
                styleClass="rounded-xl font-bold text-xs py-3 px-5 border border-onas-primary/20 hover:bg-onas-primary/5">
              </p-button>
            </div>
          </div>
        </div>
      </div>

      <!-- Empty State if request not found -->
      <div *ngIf="!demande() && !loading()" class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-12 text-center shadow-sm">
        <app-empty-state
          [title]="'gestion_branchements.no_data' | translate"
          [description]="'gestion_branchements.no_data_desc' | translate"
          icon="pi pi-file">
        </app-empty-state>
      </div>

      <!-- Loading overlay -->
      <div *ngIf="loading()" class="flex justify-center items-center py-20">
        <i class="pi pi-spin pi-spinner text-4xl text-onas-primary"></i>
      </div>

      <!-- Communication Create Dialog -->
      <app-communication-create-dialog
        [(visible)]="communicationDialogVisible"
        [targetType]="'BRANCHEMENT'"
        [targetId]="demande()?.id || null"
        [targetReference]="demande()?.numeroDemande || null"
        [citizenLogin]="demande()?.demandeur || null"
        [lockTarget]="true"
      ></app-communication-create-dialog>

      <!-- Dialog: REFUSER VOIRIE MODAL -->
      <p-dialog 
        [(visible)]="refuserVoirieDialogVisible" 
        [header]="'gestion_branchements.dlg_refuser_voirie_title' | translate" 
        [modal]="true" 
        [style]="{ width: '90vw', maxWidth: '500px' }"
        [draggable]="false" 
        [resizable]="false"
        styleClass="rounded-2xl shadow-xl border border-onas-border-card">
        <div class="flex flex-col gap-4 font-sans py-1 text-start" [dir]="isAr() ? 'rtl' : 'ltr'">
          <div class="flex flex-col gap-2">
            <label for="dlg_refus_voirie_motif" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_refuser_voirie_motif' | translate }} <span class="text-red-500">*</span>
            </label>
            <textarea
              id="dlg_refus_voirie_motif"
              pInputTextarea
              [(ngModel)]="refuserVoirieForm.motif"
              rows="4"
              maxlength="1000"
              [placeholder]="'gestion_branchements.dlg_refuser_voirie_motif_placeholder' | translate"
              class="w-full rounded-xl border border-onas-border-card p-3 text-xs outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10">
            </textarea>
            <span *ngIf="refuserVoirieForm.error" class="text-[10px] font-bold text-red-500 flex items-center gap-1">
              <i class="pi pi-exclamation-triangle"></i> {{ refuserVoirieForm.error }}
            </span>
          </div>

          <div class="flex flex-col gap-2">
            <label for="dlg_refus_voirie_comm" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_refuser_voirie_comment' | translate }}
            </label>
            <input 
              id="dlg_refus_voirie_comm"
              pInputText
              type="text"
              [(ngModel)]="refuserVoirieForm.commentaire"
              [placeholder]="'gestion_branchements.dlg_refuser_voirie_comment_placeholder' | translate"
              class="w-full rounded-xl border border-onas-border-card py-2.5 px-3 text-xs outline-none focus:border-onas-ui-text-accent"
            />
          </div>

          <div class="flex justify-end gap-2.5 pt-4 border-t border-onas-border-subtle/30 mt-2">
            <button pButton 
              [label]="'btn_annuler' | translate" 
              class="p-button-text p-button-secondary rounded-xl font-bold text-xs" 
              (click)="refuserVoirieDialogVisible = false">
            </button>
            <button pButton 
              [label]="'gestion_branchements.btn_refuser_voirie' | translate" 
              [disabled]="isSubmittingVoirie()"
              class="p-button-danger rounded-xl font-bold text-xs px-5" 
              (click)="submitRefuserVoirie()">
            </button>
          </div>
        </div>
      </p-dialog>

      <!-- Dialog 1: VALIDATION MODAL -->
      <p-dialog 
        [(visible)]="validerDialogVisible" 
        [header]="'gestion_branchements.dlg_validate_title' | translate" 
        [modal]="true" 
        [style]="{ width: '90vw', maxWidth: '500px' }"
        [draggable]="false"
        [resizable]="false"
        [closable]="!isSubmittingValidation()"
        styleClass="rounded-2xl shadow-xl border border-onas-border-card">
        <div class="flex flex-col gap-4 text-start font-sans mt-2 py-1" [dir]="isAr() ? 'rtl' : 'ltr'">
          <p class="text-xs text-onas-text-muted leading-relaxed">
            {{ 'gestion_branchements.dlg_validate_desc' | translate }}
          </p>

          <!-- Read-only arrondissement contextual info -->
          <div class="bg-onas-bg-card/40 rounded-xl p-3 border border-onas-border-card/40 text-[11px] font-semibold text-onas-text-muted flex justify-between items-center">
            <span>{{ 'gestion_branchements.dlg_validate_arrondissement' | translate }} :</span>
            <span class="font-bold text-onas-text-body">{{ demande()?.libelleArrondissement || demande()?.codeArrondissement || '-' }}</span>
          </div>

          <div class="flex flex-col gap-2">
            <label for="dlg_sic" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_validate_sic_field' | translate }} *
            </label>
            <input 
              id="dlg_sic" 
              pInputText 
              type="text" 
              inputmode="numeric"
              pattern="[0-9]*"
              [(ngModel)]="validerForm.sicNum" 
              (ngModelChange)="validerForm.error = ''"
              (keypress)="keyPressNumbers($event)"
              [placeholder]="'gestion_branchements.dlg_validate_sic_placeholder' | translate"
              [disabled]="isSubmittingValidation()"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10"
            />
            <span *ngIf="validerForm.error" class="text-[10px] font-bold text-red-500 flex items-center gap-1 mt-0.5">
              <i class="pi pi-exclamation-triangle"></i> {{ validerForm.error }}
            </span>
          </div>

          <div class="flex justify-end gap-2.5 pt-4 border-t border-onas-border-subtle/30 mt-2">
            <button pButton 
              [label]="'btn_annuler' | translate" 
              [disabled]="isSubmittingValidation()"
              class="p-button-text p-button-secondary rounded-xl font-bold text-xs" 
              (click)="validerDialogVisible = false">
            </button>
            <button pButton 
              [label]="'btn_valider' | translate" 
              [disabled]="isSubmittingValidation()"
              class="p-button-success rounded-xl font-bold text-xs px-5" 
              (click)="submitValidation()">
            </button>
          </div>
        </div>
      </p-dialog>

      <!-- Dialog 2: REJECT MODAL -->
      <p-dialog 
        [(visible)]="rejectDialogVisible" 
        [header]="'gestion_branchements.dlg_reject_title' | translate" 
        [modal]="true" 
        [draggable]="false"
        [resizable]="false"
        styleClass="rounded-2xl shadow-xl border border-onas-border-card reject-dialog">
        <div class="reject-form font-sans py-1" [dir]="isAr() ? 'rtl' : 'ltr'">
          
          <div class="reject-field">
            <label for="dlg_rej_motif" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_reject_reason' | translate }} <span class="text-red-500">*</span>
            </label>
            <textarea
              id="dlg_rej_motif"
              pInputTextarea
              [(ngModel)]="rejectForm.motif"
              #motifInput="ngModel"
              rows="5"
              maxlength="1000"
              [placeholder]="'gestion_branchements.dlg_reject_reason_placeholder' | translate"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-red-500 focus:ring-2 focus:ring-red-500/10"
            ></textarea>
            
            <div class="flex items-center justify-between mt-0.5">
              <span *ngIf="rejectForm.error" class="text-[10px] font-bold text-red-500 flex items-center gap-1">
                <i class="pi pi-exclamation-triangle"></i> {{ rejectForm.error }}
              </span>
              <span *ngIf="!rejectForm.error && (motifInput.dirty || motifInput.touched) && (!rejectForm.motif || !rejectForm.motif.trim())" class="text-[10px] font-bold text-red-500 flex items-center gap-1">
                <i class="pi pi-exclamation-triangle"></i> {{ 'gestion_branchements.dlg_reject_required_err' | translate }}
              </span>
              <span *ngIf="!rejectForm.error && !((motifInput.dirty || motifInput.touched) && (!rejectForm.motif || !rejectForm.motif.trim())) && rejectForm.motif && rejectForm.motif.trim() && rejectForm.motif.trim().length < 5" class="text-[10px] font-bold text-red-500 flex items-center gap-1">
                <i class="pi pi-exclamation-triangle"></i> {{ isAr() ? 'الرجاء إدخال سبب رفض مفصل.' : 'Veuillez saisir un motif plus significatif (min 5 caractères).' }}
              </span>
              <span *ngIf="!rejectForm.error && !((motifInput.dirty || motifInput.touched) && (!rejectForm.motif || !rejectForm.motif.trim())) && !(rejectForm.motif && rejectForm.motif.trim() && rejectForm.motif.trim().length < 5)"></span>
              
              <span class="field-counter">
                {{ rejectForm.motif.length }}/1000
              </span>
            </div>
          </div>

          <div class="reject-field reject-field--internal">
            <label for="dlg_rej_comm" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_reject_comment' | translate }} 
              <span class="text-onas-text-muted font-normal text-[10px] lowercase italic">
                {{ 'gestion_branchements.dlg_reject_comment_hint' | translate }}
              </span>
            </label>
            <textarea
              id="dlg_rej_comm"
              pInputTextarea
              rows="4"
              maxlength="1000"
              [(ngModel)]="rejectForm.commentaire"
              [placeholder]="'gestion_branchements.dlg_reject_comment_placeholder' | translate"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10"
            ></textarea>
            
            <div class="flex items-center justify-between mt-0.5">
              <span></span>
              <span class="field-counter">
                {{ rejectForm.commentaire.length }}/1000
              </span>
            </div>
          </div>

          <div class="dialog-footer pt-4 border-t border-onas-border-subtle/30 mt-2">
            <button 
              pButton 
              [label]="'btn_annuler' | translate" 
              class="p-button-text p-button-secondary rounded-xl font-bold text-xs" 
              (click)="rejectDialogVisible = false">
            </button>
            <button 
              pButton 
              [label]="'gestion_branchements.dlg_reject_btn_submit' | translate" 
              [disabled]="!rejectForm.motif || !rejectForm.motif.trim() || rejectForm.motif.trim().length < 5 || processing()"
              icon="pi pi-ban"
              class="p-button-danger rounded-xl font-bold text-xs px-5" 
              (click)="submitRejection()">
            </button>
          </div>
        </div>
      </p-dialog>

      <!-- Dialog 3: COMPLEMENT MODAL -->
      <p-dialog 
        [(visible)]="complementDialogVisible" 
        [header]="'gestion_branchements.dlg_complement_title' | translate" 
        [modal]="true" 
        [style]="{ width: '90vw', maxWidth: '600px' }"
        [draggable]="false"
        [resizable]="false"
        styleClass="rounded-2xl shadow-xl border border-onas-border-card onas-complement-dialog">
        <div class="flex flex-col gap-4 text-start font-sans mt-2 py-1" [dir]="isAr() ? 'rtl' : 'ltr'">
          
          <div class="flex flex-col gap-2">
            <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-2">
              <span class="text-[11px] font-black text-onas-text-title uppercase tracking-wider">
                {{ isAr() ? 'الوثائق المطلوبة' : 'Documents requis' }}
              </span>
              <button 
                type="button" 
                pButton 
                icon="pi pi-plus" 
                [label]="isAr() ? 'إضافة وثيقة' : 'Ajouter un document'" 
                class="p-button-outlined p-button-sm rounded-xl font-bold px-3 py-1.5"
                (click)="addComplementDocumentRow()">
              </button>
            </div>
            
            <div class="flex flex-col gap-3 max-h-[250px] overflow-y-auto pr-1 py-1">
              <div *ngFor="let row of complementForm.documents; let idx = index" class="flex flex-col sm:flex-row items-center gap-3 p-3 rounded-xl border border-onas-border-subtle bg-slate-50/50 dark:bg-zinc-800/10 relative">
                
                <!-- Document Type Select -->
                <div class="w-full sm:flex-1 flex flex-col gap-1">
                  <p-select
                    [options]="docTypeOptions"
                    optionLabel="label"
                    optionValue="value"
                    [(ngModel)]="row.docCode"
                    (ngModelChange)="onComplementDocChange(idx, $event)"
                    appendTo="body"
                    panelStyleClass="onas-complement-document-panel"
                    class="w-full text-xs font-semibold"
                    styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
                  >
                    <ng-template pTemplate="selectedItem" let-selectedOption>
                      <div class="flex items-center justify-start w-full mt-1">
                        {{ isAr() ? selectedOption.labelAr : selectedOption.label }}
                      </div>
                    </ng-template>
                    <ng-template pTemplate="item" let-option>
                      {{ isAr() ? option.labelAr : option.label }}
                    </ng-template>
                  </p-select>
                </div>

                <!-- Required Checkbox -->
                <div class="flex items-center gap-2 self-start sm:self-center">
                  <input 
                    type="checkbox" 
                    [id]="'req_chk_' + idx" 
                    [(ngModel)]="row.required" 
                    class="w-4 h-4 rounded text-[#09549e] focus:ring-[#09549e] border-onas-border-card"
                  />
                  <label [for]="'req_chk_' + idx" class="text-xs font-bold text-onas-text-title select-none cursor-pointer">
                    {{ isAr() ? 'إجباري' : 'Obligatoire' }}
                  </label>
                </div>

                <!-- Delete Row Button -->
                <button 
                  type="button" 
                  pButton 
                  icon="pi pi-trash" 
                  severity="danger" 
                  [text]="true" 
                  [disabled]="complementForm.documents.length <= 1"
                  class="rounded-xl p-button-sm self-end sm:self-center"
                  (click)="removeComplementDocumentRow(idx)">
                </button>
              </div>
            </div>
          </div>

          <div class="flex flex-col gap-2">
            <label for="dlg_comp_comm" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.dlg_complement_comment' | translate }} *</label>
            <textarea
              id="dlg_comp_comm"
              pInputTextarea
              [autoResize]="true"
              rows="4"
              maxLength="1000"
              [(ngModel)]="complementForm.commentaire"
              [placeholder]="isAr() ? 'يرجى توضيح الوثائق أو المعلومات المطلوبة من المواطن...' : 'Veuillez expliquer précisément les documents ou informations attendus du citoyen...'"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10 onas-textarea"
            ></textarea>
            <div class="flex items-center justify-between mt-0.5">
              <span *ngIf="complementForm.error" class="text-[10px] font-bold text-red-500 flex items-center gap-1">
                <i class="pi pi-exclamation-triangle"></i> {{ complementForm.error }}
              </span>
              <span *ngIf="!complementForm.error"></span>
              <span class="text-[10px] font-semibold text-onas-text-muted">
                {{ complementForm.commentaire.length }}/1000
              </span>
            </div>
          </div>

          <div class="flex justify-end gap-2.5 pt-4 border-t border-onas-border-subtle/30 mt-2">
            <button pButton [label]="'btn_annuler' | translate" class="p-button-text p-button-secondary rounded-xl font-bold text-xs" (click)="complementDialogVisible = false"></button>
            <button pButton [label]="'btn_valider' | translate" class="p-button-warning rounded-xl font-bold text-xs px-5" (click)="submitComplement()"></button>
          </div>
        </div>
      </p-dialog>

      <!-- Dialog 4: TRANSFER MODAL -->
      <p-dialog 
        [(visible)]="transferDialogVisible" 
        [header]="'gestion_branchements.dlg_transfer_title' | translate" 
        [modal]="true" 
        [style]="{ width: '90vw', maxWidth: '500px' }"
        [draggable]="false"
        [resizable]="false"
        styleClass="rounded-2xl shadow-xl border border-onas-border-card">
        <div class="flex flex-col gap-4 text-start font-sans mt-2 py-1" [dir]="isAr() ? 'rtl' : 'ltr'">
          
          <div class="flex flex-col gap-1">
            <span class="text-[10px] font-bold text-onas-text-muted uppercase tracking-wider">{{ 'gestion_branchements.dlg_transfer_current' | translate }}</span>
            <span class="text-xs font-bold text-onas-text-title py-2 px-3 bg-onas-ui-hover rounded-xl border border-onas-border-card select-none">
              {{ demande()?.libelleArrondissement || demande()?.codeArrondissement || '-' }}
            </span>
          </div>

          <div class="flex flex-col gap-2">
            <label for="dlg_trans_new" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.dlg_transfer_new' | translate }} *</label>
            <p-select
              id="dlg_trans_new"
              [options]="transferArrondissementOptions"
              optionLabel="arrondissement"
              optionValue="arrondissement"
              [(ngModel)]="transferForm.newArrondissement"
              appendTo="body"
              panelStyleClass="onas-complement-document-panel"
              class="w-full"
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

          <div class="flex flex-col gap-2">
            <label for="dlg_trans_reason" class="text-[11px] font-bold text-onas-text-title">{{ 'gestion_branchements.dlg_transfer_reason' | translate }} *</label>
            <input 
              id="dlg_trans_reason" 
              pInputText 
              type="text" 
              [(ngModel)]="transferForm.motif" 
              [placeholder]="'gestion_branchements.dlg_transfer_reason_placeholder' | translate"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10"
            />
            <span *ngIf="transferForm.error" class="text-[10px] font-bold text-red-500 flex items-center gap-1 mt-0.5">
              <i class="pi pi-exclamation-triangle"></i> {{ transferForm.error }}
            </span>
          </div>

          <div class="flex justify-end gap-2.5 pt-4 border-t border-onas-border-subtle/30 mt-2">
            <button pButton [label]="'btn_annuler' | translate" class="p-button-text p-button-secondary rounded-xl font-bold text-xs" (click)="transferDialogVisible = false"></button>
            <button pButton [label]="'btn_valider' | translate" class="p-button-primary rounded-xl font-bold text-xs px-5" (click)="submitTransfer()"></button>
          </div>
        </div>
      </p-dialog>

      <!-- Document Preview Dialog -->
      <p-dialog 
        [(visible)]="previewVisible" 
        [modal]="true" 
        [style]="{ width: '90vw', maxWidth: '1000px', height: '90vh' }"
        [contentStyle]="{ height: 'calc(100% - 50px)', padding: '0' }"
        [draggable]="false"
        [resizable]="false"
        [dismissableMask]="true"
        (onHide)="closePreview()"
        styleClass="rounded-2xl overflow-hidden shadow-2xl font-sans animate-fadein">
        
        <ng-template pTemplate="header">
          <div class="flex flex-col text-start">
            <div class="text-lg font-bold text-onas-text-title">
              {{ 'gestion_branchements.documents.preview_title' | translate }}
              :
              {{ previewDocumentLabel }}
            </div>

            @if (previewFileName) {
              <div class="mt-1 text-xs font-medium text-onas-text-muted select-all">
                {{ previewFileName }}
              </div>
            }
          </div>
        </ng-template>
        
        @if (previewLoading) {
          <div class="flex justify-center items-center h-full bg-slate-50 dark:bg-zinc-950">
            <i class="pi pi-spin pi-spinner text-4xl text-[#09549e]"></i>
          </div>
        } @else {
          <div class="w-full h-full flex flex-col bg-slate-50 dark:bg-zinc-950 p-4" [dir]="isAr() ? 'rtl' : 'ltr'">
            @if (isPdfPreview() && previewSafeUrl) {
              <iframe 
                [src]="previewSafeUrl" 
                class="w-full h-full border-0 rounded-xl shadow-sm bg-white"
                [title]="isAr() ? 'معاينة PDF' : 'Aperçu PDF'">
              </iframe>
            } @else if (isImagePreview() && previewSafeUrl) {
              <div class="w-full h-full flex items-center justify-center overflow-auto p-4 bg-zinc-900/5 dark:bg-black/40 rounded-xl border border-dashed border-slate-200 dark:border-zinc-800">
                <img 
                  [src]="previewSafeUrl" 
                  class="max-w-full max-h-full object-contain rounded-lg shadow-md"
                  [alt]="previewFileName" />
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
                  (click)="downloadCurrentPreviewDocument()">
                </button>
              </div>
            }
          </div>
        }
      </p-dialog>

      <!-- Dialog 5: UPDATE SIC PRESTATION MODAL -->
      <p-dialog 
        [(visible)]="updatePrestationDialogVisible" 
        [header]="'gestion_branchements.dlg_update_prestation_title' | translate" 
        [modal]="true" 
        [style]="{ width: '90vw', maxWidth: '500px' }"
        [draggable]="false"
        [resizable]="false"
        [closable]="!isSubmittingUpdatePrestation()"
        styleClass="rounded-2xl shadow-xl border border-onas-border-card">
        <div class="flex flex-col gap-4 text-start font-sans mt-2 py-1" [dir]="isAr() ? 'rtl' : 'ltr'">
          
          <!-- Current Prestation display -->
          <div class="bg-onas-bg-card/40 rounded-xl p-3 border border-onas-border-card/40 text-[11px] font-semibold text-onas-text-muted flex justify-between items-center">
            <span>{{ 'gestion_branchements.dlg_update_prestation_current' | translate }} :</span>
            <span class="font-bold text-onas-text-body font-mono">{{ demande()?.numeroPrestationSic || '-' }}</span>
          </div>

          <!-- New Prestation Field -->
          <div class="flex flex-col gap-2">
            <label for="dlg_update_sic" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_update_prestation_new' | translate }} *
            </label>
            <input 
              id="dlg_update_sic" 
              pInputText 
              type="text" 
              inputmode="numeric"
              pattern="[0-9]*"
              [(ngModel)]="updatePrestationForm.newSicNum" 
              (ngModelChange)="updatePrestationForm.error = ''"
              (keypress)="keyPressNumbers($event)"
              [placeholder]="'gestion_branchements.dlg_validate_sic_placeholder' | translate"
              [disabled]="isSubmittingUpdatePrestation()"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10"
            />
          </div>

          <!-- Modification Motif Field -->
          <div class="flex flex-col gap-2">
            <label for="dlg_update_motif" class="text-[11px] font-bold text-onas-text-title">
              {{ 'gestion_branchements.dlg_update_prestation_motif' | translate }} *
            </label>
            <textarea 
              id="dlg_update_motif" 
              pInputTextarea 
              [rows]="3"
              [(ngModel)]="updatePrestationForm.motif" 
              (ngModelChange)="updatePrestationForm.error = ''"
              [placeholder]="'gestion_branchements.dlg_update_prestation_motif_placeholder' | translate"
              [disabled]="isSubmittingUpdatePrestation()"
              class="w-full rounded-xl border border-onas-border-card py-3 px-4 text-xs font-semibold outline-none focus:border-onas-ui-text-accent focus:ring-2 focus:ring-onas-primary/10 resize-none"
            ></textarea>
          </div>

          <!-- Help Text -->
          <p class="text-[10px] text-onas-text-muted leading-relaxed">
            <i class="pi pi-info-circle text-[9px] mr-1"></i>
            {{ 'gestion_branchements.dlg_update_prestation_help' | translate }}
          </p>

          <!-- Error Message Display -->
          <span *ngIf="updatePrestationForm.error" class="text-[10px] font-bold text-red-500 flex items-center gap-1 mt-0.5">
            <i class="pi pi-exclamation-triangle"></i> {{ updatePrestationForm.error }}
          </span>

          <!-- Actions -->
          <div class="flex justify-end gap-2.5 pt-4 border-t border-onas-border-subtle/30 mt-2">
            <button pButton 
              [label]="'btn_annuler' | translate" 
              class="p-button-text p-button-secondary rounded-xl font-bold text-xs" 
              [disabled]="isSubmittingUpdatePrestation()"
              (click)="updatePrestationDialogVisible = false">
            </button>
            <button pButton 
              [label]="'gestion_branchements.dlg_update_prestation_btn_submit' | translate" 
              class="p-button-primary rounded-xl font-bold text-xs px-5" 
              [disabled]="isSubmittingUpdatePrestation()"
              (click)="submitUpdatePrestation()">
            </button>
          </div>
        </div>
      </p-dialog>
    </div>
  `
})
export class BranchementDetailComponent implements OnInit, OnDestroy {
  private readonly branchementService = inject(AdminBranchementService);
  private readonly languageService = inject(LanguageService);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly translate = inject(TranslateService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly destroyRef = inject(DestroyRef);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly apiMessageService = inject(ApiMessageService);
  private readonly loaderStore = inject(LoaderStore);

  demande = signal<BranchementAdminDetailDto | null>(null);
  loading = signal(false);
  processing = signal(false);
  readonly isSubmittingValidation = signal(false);

  readonly devisList = signal<AdminDevisDto[]>([]);
  readonly loadingDevis = signal<boolean>(false);
  readonly downloadingDevisId = signal<string | null>(null);
  readonly validatingDevisId = signal<string | null>(null);

  // Facility Payment State
  readonly facilityPayment = signal<FacilityPaymentAdminDto | null>(null);
  readonly loadingFacilityPayment = signal<boolean>(false);
  readonly previewingCommitment = signal<boolean>(false);
  readonly downloadingCommitment = signal<boolean>(false);

  // Dialog Visibilities
  validerDialogVisible = false;
  communicationDialogVisible = false;
  updatePrestationDialogVisible = false;
  rejectDialogVisible = false;
  complementDialogVisible = false;
  transferDialogVisible = false;
  previewVisible = false;
  refuserVoirieDialogVisible = false;
  readonly isSubmittingVoirie = signal(false);

  // Document Preview State
  previewUrl: SafeResourceUrl | null = null;
  previewSafeUrl: SafeResourceUrl | null = null;
  previewMimeType = '';
  previewFileName = '';
  previewDocumentLabel = '';
  previewLoading = false;
  previewDoc: PieceJointeDto | null = null;
  readonly previewingDocumentId = signal<string | null>(null);
  readonly downloadingDocumentId = signal<string | null>(null);
  readonly isSubmittingUpdatePrestation = signal(false);
  private previewObjectUrl: string | null = null;

  // Dialog Forms
  validerForm = { sicNum: '', error: '' };
  updatePrestationForm = { newSicNum: '', motif: '', error: '' };
  rejectForm = { motif: '', commentaire: '', error: '' };
  complementForm = { documents: [] as any[], commentaire: '', error: '' };
  transferForm = { newArrondissement: '', motif: '', error: '' };
  refuserVoirieForm = { motif: '', commentaire: '', error: '' };

  readonly docTypeOptions = [
    { label: "Copie Carte d'Identité (CIN)", labelAr: 'نسخة من بطاقة التعريف الوطنية', value: 'CIN' },
    { label: 'Dernière facture SONEDE', labelAr: 'آخر فاتورة الشركة التونسية لاستغلال وتوزيع المياه', value: 'SONEDE' },
    { label: 'Autorisation de bâtir', labelAr: 'رخصة بناء', value: 'AUTORISATION' },
    { label: 'Plan de situation', labelAr: 'مثال موقعي', value: 'PLAN' },
    { label: 'Registre commercial', labelAr: 'سجل تجاري', value: 'REGISTRE' },
    { label: 'Cahier des charges', labelAr: 'دفتر الشروط', value: 'CAHIER' },
    { label: 'Autre document', labelAr: 'وثيقة أخرى', value: 'AUTRE' }
  ];

  transferArrondissementOptions: any[] = [];

  ngOnInit() {
    this.loadDemande();
    this.loadArrondissements();
  }

  isAr(): boolean {
    return this.languageService.currentLang() === 'ar';
  }

  isStatus(statut: string | undefined, type: 'brouillon' | 'attente_pj' | 'en_cours' | 'validee' | 'rejetee' | 'attente_complement'): boolean {
    if (!statut) return type === 'brouillon';
    const statusLower = statut.toLowerCase();
    switch (type) {
      case 'validee':
        return statusLower.includes('valid') || statusLower.includes('مقبول') || statusLower.includes('approuv') || statusLower === '3';
      case 'rejetee':
        return statusLower.includes('rejet') || statusLower.includes('مرفوض') || statusLower.includes('refus') || statusLower === '4';
      case 'en_cours':
        return statusLower.includes('en cours') || statusLower.includes('traitement') || statusLower.includes('instruction') || statusLower.includes('دراسة') || statusLower === '2';
      case 'attente_complement':
        return statusLower.includes('complément') || statusLower.includes('استكمال') || statusLower.includes('تكميل') || statusLower === '5';
      case 'attente_pj':
        return statusLower.includes('pièces') || statusLower.includes('المرفقات') || statusLower.includes('attente de') || statusLower === '1';
      case 'brouillon':
        return statusLower.includes('brouillon') || statusLower.includes('مسودة') || statusLower === '0';
      default:
        return false;
    }
  }

  loadDemande(silent = false) {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.router.navigate(['/gestion-branchements']);
      return;
    }

    if (!silent) {
      this.loading.set(true);
    }
    this.branchementService.getById(id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        if (!silent) {
          this.loading.set(false);
        }
      })
    ).subscribe({
      next: (data) => {
        this.demande.set(data);
        if (data?.facilityPayment !== undefined) {
          this.facilityPayment.set(data.facilityPayment);
        } else if (data?.id) {
          this.loadFacilityPayment(data.id);
        } else {
          this.facilityPayment.set(null);
        }
        if (data?.id) {
          this.loadDevis(data.id);
        }
      },
      error: (err) => {
        console.error('Failed to load connection request details:', err);
        this.demande.set(null);
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ' : 'Erreur',
          detail: this.isAr() ? 'مطلب الربط غير موجود' : 'Demande introuvable.'
        });
      }
    });
  }

  loadDevis(id: string) {
    this.loadingDevis.set(true);
    this.branchementService.getDevis(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingDevis.set(false))
      )
      .subscribe({
        next: (devis) => {
          this.devisList.set(devis || []);
        },
        error: (err) => {
          console.error('Failed to load devis', err);
        }
      });
  }

  loadFacilityPayment(id: string): void {
    this.loadingFacilityPayment.set(true);
    this.branchementService.getFacilityPayment(id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loadingFacilityPayment.set(false))
    ).subscribe({
      next: (facility) => {
        this.facilityPayment.set(facility);
      },
      error: (err) => {
        console.error('Failed to load facility payment details:', err);
        this.facilityPayment.set(null);
      }
    });
  }

  formatFacilityDuration(durationYears?: number): string {
    if (!durationYears) return '-';
    if (this.isAr()) {
      return durationYears === 1 ? 'سنة واحدة' : `${durationYears} سنوات`;
    }
    return durationYears === 1 ? '1 an' : `${durationYears} ans`;
  }

  formatFileSize(bytes?: number): string {
    if (bytes === undefined || bytes === null) return '-';
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(2)} MB`;
  }

  previewDevisPdf(devis: AdminDevisDto) {
    const id = this.demande()?.id;
    if (!id || !devis?.id) return;

    this.downloadingDevisId.set(devis.id);
    this.branchementService.getDevisPdf(id, devis.id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.downloadingDevisId.set(null))
      )
      .subscribe({
        next: (response) => {
          const blob = response.body;
          if (!blob) return;
          const url = window.URL.createObjectURL(blob);
          window.open(url, '_blank');
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'خطأ' : 'Erreur',
            detail: this.isAr() ? 'فشل تحميل مستند عرض السعر.' : 'Impossible de charger le document du devis.'
          });
        }
      });
  }

  onValiderDevisBureau(devis: AdminDevisDto) {
    const id = this.demande()?.id;
    if (!id || !devis?.id) return;

    const summaryMsg = this.isAr()
      ? `تأكيد الاعتماد الاستثنائي لعرض السعر ${devis.referenceDevis} بمبلغ ${devis.montant} د.ت؟\nهذا العرض منتهي الصلاحية. هذا الإجراء سيمكّن المواطن من المتابعة إلى الدفع.`
      : `Confirmer la validation exceptionnelle du devis ${devis.referenceDevis} d'un montant de ${devis.montant} DT ?\nCe devis est expiré. Cette action autorisera le citoyen à poursuivre avec un mode de paiement.`;

    this.confirmationService.confirm({
      header: this.isAr() ? 'الاعتماد الاستثنائي لعرض السعر' : 'Validation exceptionnelle du devis',
      message: summaryMsg,
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: this.isAr() ? 'تأكيد الاعتماد' : 'Valider exceptionnellement',
      rejectLabel: this.isAr() ? 'إلغاء' : 'Annuler',
      acceptButtonStyleClass: 'p-button-warning rounded-xl font-bold text-xs',
      rejectButtonStyleClass: 'p-button-outlined rounded-xl font-bold text-xs',
      accept: () => {
        this.validatingDevisId.set(devis.id);
        this.branchementService.validerDevisBureau(id, devis.id)
          .pipe(
            takeUntilDestroyed(this.destroyRef),
            finalize(() => this.validatingDevisId.set(null))
          )
          .subscribe({
            next: (res) => {
              this.messageService.add({
                severity: 'success',
                summary: this.isAr() ? 'تم الاعتماد' : 'Devis validé',
                detail: res?.message || (this.isAr() ? 'تم اعتماد عرض السعر بنجاح.' : 'Le devis a été validé avec succès.')
              });
              this.loadDevis(id);
              this.loadDemande(true);
            },
            error: (err) => {
              this.messageService.add({
                severity: 'error',
                summary: this.isAr() ? 'خطأ' : 'Erreur',
                detail: err?.error?.message || (this.isAr() ? 'فشل اعتماد عرض السعر.' : 'Échec de la validation du devis.')
              });
            }
          });
      }
    });
  }

  loadArrondissements() {
    this.branchementService.getArrondissements().pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe({
      next: (list) => {
        this.transferArrondissementOptions = list || [];
        if (list && list.length > 0) {
          this.transferForm.newArrondissement = list[0].arrondissement;
        }
      }
    });
  }

  // --- ACTIONS CONTROLS ---

  canModifySicPrestation(): boolean {
    const d = this.demande();
    if (!d) return false;
    if (!d.numeroPrestationSic) return false;
    if (d.etat !== '3') return false;
    if (d.statutPaiement === 'PAID' || d.statutPaiement === 'PROCESSING') return false;
    return true;
  }

  openUpdatePrestationDialog() {
    this.updatePrestationForm.newSicNum = '';
    this.updatePrestationForm.motif = '';
    this.updatePrestationForm.error = '';
    this.updatePrestationDialogVisible = true;
  }

  submitUpdatePrestation() {
    if (this.isSubmittingUpdatePrestation()) return;
    
    const newSic = this.updatePrestationForm.newSicNum.trim();
    const motif = this.updatePrestationForm.motif.trim();
    
    if (!newSic) {
      this.updatePrestationForm.error = this.translate.instant('gestion_branchements.dlg_validate_required_err');
      return;
    }
    
    if (!/^\d+$/.test(newSic)) {
      this.updatePrestationForm.error = this.isAr()
        ? 'رقم الخدمة يجب أن يحتوي على أرقام فقط.'
        : 'Le numéro de prestation doit contenir uniquement des chiffres.';
      return;
    }
    
    if (newSic === this.demande()?.numeroPrestationSic) {
      this.updatePrestationForm.error = this.isAr()
        ? 'رقم الخدمة الجديد مطابق للرقم الحالي.'
        : 'Le nouveau numéro de prestation SIC est identique au numéro actuel.';
      return;
    }
    
    if (!motif || motif.length < 5) {
      this.updatePrestationForm.error = this.isAr()
        ? 'سبب التعديل إجباري ويجب أن يحتوي على 5 أحرف على الأقل.'
        : 'Le motif de modification est obligatoire et doit contenir au moins 5 caractères.';
      return;
    }
    
    this.isSubmittingUpdatePrestation.set(true);
    this.loaderStore.start(0);
    this.updatePrestationForm.error = '';
    
    this.branchementService.updateNumeroPrestationSic(this.demande()!.id, newSic, motif).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.isSubmittingUpdatePrestation.set(false);
        this.loaderStore.stop();
      })
    ).subscribe({
      next: (res: any) => {
        this.messageService.add({
          severity: 'success',
          summary: this.translate.instant('common.success'),
          detail: this.isAr()
            ? 'تم تعديل رقم خدمة SIC بنجاح.'
            : 'Le numéro de prestation SIC a été modifié avec succès.',
          life: 5000
        });
        this.updatePrestationDialogVisible = false;
        this.loadDemande(true);
      },
      error: (err) => {
        console.error('Prestation update failed:', err);
        const payload = err.error;
        const message = this.apiMessageService.resolveApiMessage(payload);
        
        this.updatePrestationForm.error = message;
        
        this.messageService.add({
          severity: 'error',
          summary: this.translate.instant('common.error'),
          detail: message,
          life: 5000
        });
      }
    });
  }

  openCommunicationDialog() {
    this.communicationDialogVisible = true;
  }

  openValidationDialog() {
    this.validerForm.sicNum = '';
    this.validerForm.error = '';
    this.validerDialogVisible = true;
  }

  submitValidation() {
    if (this.isSubmittingValidation()) return;
    const val = this.validerForm.sicNum.trim();
    if (!val) {
      this.validerForm.error = this.translate.instant('gestion_branchements.dlg_validate_required_err');
      return;
    }

    if (!/^\d+$/.test(val)) {
      this.validerForm.error = this.isAr()
        ? 'رقم الخدمة يجب أن يحتوي على أرقام فقط.'
        : 'Le numéro de prestation doit contenir uniquement des chiffres.';
      return;
    }

    this.isSubmittingValidation.set(true);
    this.loaderStore.start(0);
    this.validerForm.error = '';

    this.branchementService.validateAdmin(this.demande()!.id, val).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.isSubmittingValidation.set(false);
        this.loaderStore.stop();
      })
    ).subscribe({
      next: (res: any) => {
        if (res.alreadyProcessed) {
          this.messageService.add({
            severity: 'info',
            summary: this.isAr() ? 'معلومات' : 'Information',
            detail: res.message || 'Cette demande est déjà validée.',
            life: 5000
          });
        } else if (res.emailSent) {
          this.messageService.add({
            severity: 'success',
            summary: this.translate.instant('common.success'),
            detail: res.message || 'La demande a été validée et le citoyen a été informé.',
            life: 5000
          });
        } else {
          this.messageService.add({
            severity: 'warn',
            summary: this.isAr() ? 'تنبيه' : 'Attention',
            detail: res.message || "La demande a été validée, mais le-mail na pas pu être envoyé.",
            life: 6000
          });
        }
        this.validerDialogVisible = false;
        this.loadDemande(true);
      },
      error: (err) => {
        console.error('Validation failed:', err);
        const payload = err.error;
        const message = this.apiMessageService.resolveApiMessage(payload);

        this.validerForm.error = message;

        this.messageService.add({
          severity: 'error',
          summary: this.translate.instant('common.error'),
          detail: message,
          life: 5000
        });
      }
    });
  }

  keyPressNumbers(event: any) {
    const charCode = (event.which) ? event.which : event.keyCode;
    if (charCode > 31 && (charCode < 48 || charCode > 57)) {
      event.preventDefault();
      return false;
    }
    return true;
  }

  openRejectDialog() {
    this.rejectForm.motif = '';
    this.rejectForm.commentaire = '';
    this.rejectForm.error = '';
    this.rejectDialogVisible = true;
  }

  submitRejection() {
    const motif = (this.rejectForm.motif || '').trim();
    const commentaire = (this.rejectForm.commentaire || '').trim();

    if (!motif) {
      this.rejectForm.error = this.translate.instant('gestion_branchements.dlg_reject_required_err');
      return;
    }
    if (motif.length < 5) {
      this.rejectForm.error = this.isAr() ? 'الرجاء إدخال سبب رفض مفصل.' : 'Veuillez saisir un motif plus significatif (min 5 caractères).';
      return;
    }

    this.confirmationService.confirm({
      message: this.isAr() ? 'هل أنت متأكد من رفض هذا المطلب؟ هذا الإجراء نهائي.' : 'Voulez-vous rejeter définitivement cette demande de branchement ?',
      header: this.isAr() ? 'تأكيد الرفض' : 'Confirmer le rejet',
      icon: 'pi pi-ban',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.isAr() ? 'رفض' : 'Rejeter',
        severity: 'danger'
      },
      accept: () => {
        this.rejectDialogVisible = false;
        this.processing.set(true);
        this.branchementService.reject(this.demande()!.id, motif, commentaire).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.processing.set(false))
        ).subscribe({
          next: () => {
            this.messageService.add({
              severity: 'success',
              summary: this.translate.instant('lbl_success'),
              detail: this.translate.instant('gestion_branchements.toast_success'),
              life: 5000
            });
            this.loadDemande();
          },
          error: (err) => {
            console.error('Rejection failed:', err);
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: this.translate.instant('gestion_branchements.toast_error'),
              life: 5000
            });
          }
        });
      }
    });
  }

  openComplementDialog() {
    const defaultDoc = this.docTypeOptions[0];
    this.complementForm.documents = [{
      docCode: defaultDoc.value,
      required: true,
      libelle: defaultDoc.label,
      libelleAr: defaultDoc.labelAr
    }];
    this.complementForm.commentaire = '';
    this.complementForm.error = '';
    this.complementDialogVisible = true;
  }

  addComplementDocumentRow() {
    const defaultDoc = this.docTypeOptions[0];
    this.complementForm.documents.push({
      docCode: defaultDoc.value,
      required: true,
      libelle: defaultDoc.label,
      libelleAr: defaultDoc.labelAr
    });
  }

  removeComplementDocumentRow(index: number) {
    if (this.complementForm.documents.length > 1) {
      this.complementForm.documents.splice(index, 1);
    }
  }

  onComplementDocChange(index: number, value: string) {
    const option = this.docTypeOptions.find(o => o.value === value);
    if (option) {
      this.complementForm.documents[index].libelle = option.label;
      this.complementForm.documents[index].libelleAr = option.labelAr;
    }
  }

  submitComplement() {
    const comm = this.complementForm.commentaire.trim();
    if (!comm) {
      this.complementForm.error = this.translate.instant('gestion_branchements.dlg_complement_required_err');
      return;
    }

    if (this.complementForm.documents.length === 0) {
      this.complementForm.error = this.isAr() ? 'يرجى إضافة وثيقة واحدة على الأقل.' : 'Veuillez ajouter au moins un document.';
      return;
    }

    this.confirmationService.confirm({
      message: this.isAr() ? 'هل تريد إرسال طلب استكمال الوثائق للمواطن؟' : 'Voulez-vous envoyer une demande de complément d\'information au citoyen ?',
      header: this.isAr() ? 'تأكيد الطلب' : 'Confirmer la demande de complément',
      icon: 'pi pi-question-circle',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.translate.instant('btn_valider'),
        severity: 'warn'
      },
      accept: () => {
        this.complementDialogVisible = false;
        this.processing.set(true);

        const docsPayload = this.complementForm.documents.map(d => ({
          code: d.docCode,
          libelle: d.libelle,
          libelleAr: d.libelleAr,
          isRequired: d.required
        }));

        this.branchementService.requestComplement(this.demande()!.id, docsPayload, comm).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.processing.set(false))
        ).subscribe({
          next: () => {
            this.messageService.add({
              severity: 'success',
              summary: this.translate.instant('lbl_success'),
              detail: this.translate.instant('gestion_branchements.toast_success'),
              life: 5000
            });
            this.loadDemande();
          },
          error: (err) => {
            console.error('Request complement failed:', err);
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: this.translate.instant('gestion_branchements.toast_error'),
              life: 5000
            });
          }
        });
      }
    });
  }

  openTransferDialog() {
    //TODO : En cour  de construction
    this.router.navigate(['/under-construction']);
    const list = this.transferArrondissementOptions.filter(a => a.arrondissement !== this.demande()?.codeArrondissement);
    this.transferForm.newArrondissement = list.length > 0 ? list[0].arrondissement : '';
    this.transferForm.motif = '';
    this.transferForm.error = '';
    this.transferDialogVisible = true;
  }

  submitTransfer() {
    const newArr = this.transferForm.newArrondissement;
    const motif = this.transferForm.motif.trim();

    if (!newArr || !motif) {
      this.transferForm.error = this.translate.instant('gestion_branchements.dlg_transfer_required_err');
      return;
    }

    if (newArr === this.demande()?.codeArrondissement) {
      this.transferForm.error = this.translate.instant('gestion_branchements.dlg_transfer_same_err');
      return;
    }

    this.confirmationService.confirm({
      message: this.isAr() ? 'هل أنت متأكد من تحويل هذا الملف إلى دائرة أخرى؟' : 'Voulez-vous transférer ce dossier à un autre arrondissement ?',
      header: this.isAr() ? 'تأكيد التحويل' : 'Confirmer le transfert',
      icon: 'pi pi-arrow-right-arrow-left',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.translate.instant('btn_valider'),
        severity: 'primary'
      },
      accept: () => {
        this.transferDialogVisible = false;
        this.processing.set(true);
        this.branchementService.transfer(this.demande()!.id, newArr, motif).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.processing.set(false))
        ).subscribe({
          next: () => {
            this.messageService.add({
              severity: 'success',
              summary: this.translate.instant('lbl_success'),
              detail: this.translate.instant('gestion_branchements.toast_success'),
              life: 5000
            });
            this.loadDemande();
          },
          error: (err) => {
            console.error('Transfer failed:', err);
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: this.translate.instant('gestion_branchements.toast_error'),
              life: 5000
            });
          }
        });
      }
    });
  }

  // --- DOCUMENTS MANAGEMENT ---

  previewDocument(doc: PieceJointeDto) {
    const demandeId = this.demande()?.id;
    if (!demandeId || !doc.documentId) return;

    if (this.previewingDocumentId()) {
      return;
    }

    this.previewingDocumentId.set(doc.documentId);
    this.previewLoading = true;

    this.branchementService.getDocument(demandeId, doc.documentId).pipe(
      finalize(() => {
        this.previewingDocumentId.set(null);
        this.previewLoading = false;
      })
    ).subscribe({
      next: (response) => {
        const blob = response.body;
        if (!blob) {
          this.closePreview();
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'المعاينة غير متاحة' : 'Aperçu indisponible',
            detail: this.isAr() ? 'تعذر فتح الوثيقة.' : "Impossible d'ouvrir le document."
          });
          return;
        }

        this.clearPreviewResources();

        this.previewObjectUrl = URL.createObjectURL(blob);
        this.previewSafeUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.previewObjectUrl);
        this.previewUrl = this.previewSafeUrl;

        this.previewMimeType = blob.type || doc.mimeType || 'application/octet-stream';
        this.previewFileName = this.extractFileName(response) || doc.name || 'document';

        this.previewDocumentLabel = this.isAr()
          ? (doc.libelleAr || doc.libelle || doc.name || '')
          : (doc.libelle || doc.name || '');

        this.previewDoc = doc;

        queueMicrotask(() => {
          this.previewVisible = true;
        });
      },
      error: (err) => {
        console.error('Failed to preview document:', err);
        this.closePreview();
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'المعاينة غير متاحة' : 'Aperçu indisponible',
          detail: this.isAr() ? 'تعذر فتح الوثيقة.' : "Impossible d'ouvrir le document."
        });
      }
    });
  }

  private clearPreviewResources(): void {
    if (this.previewObjectUrl) {
      URL.revokeObjectURL(this.previewObjectUrl);
    }
    this.previewObjectUrl = null;
    this.previewSafeUrl = null;
    this.previewUrl = null;
    this.previewFileName = '';
    this.previewDocumentLabel = '';
    this.previewMimeType = '';
    this.previewDoc = null;
  }

  closePreview() {
    this.previewVisible = false;
    queueMicrotask(() => {
      this.clearPreviewResources();
    });
  }

  downloadCurrentPreviewDocument() {
    if (this.previewDoc) {
      this.downloadDocument(this.previewDoc);
    } else if (this.facilityPayment()?.commitmentDocument?.isAvailable) {
      this.downloadFacilityCommitment();
    }
  }

  isPdfPreview(): boolean {
    return this.previewMimeType === 'application/pdf';
  }

  isImagePreview(): boolean {
    return this.previewMimeType.startsWith('image/');
  }

  ngOnDestroy() {
    this.closePreview();
  }

  private extractFileName(response: HttpResponse<Blob>): string | null {
    const contentDisposition = response.headers.get('content-disposition');
    if (contentDisposition) {
      const filenameRegex = /filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/;
      const matches = filenameRegex.exec(contentDisposition);
      if (matches != null && matches[1]) {
        return matches[1].replace(/['"]/g, '');
      }
    }
    return null;
  }

  downloadDocument(doc: PieceJointeDto) {
    const demandeId = this.demande()?.id;
    if (!demandeId || !doc.documentId) return;

    if (this.downloadingDocumentId()) {
      return;
    }

    this.downloadingDocumentId.set(doc.documentId);

    this.branchementService.getDocument(demandeId, doc.documentId).pipe(
      finalize(() => {
        this.downloadingDocumentId.set(null);
      })
    ).subscribe({
      next: (response) => {
        const blob = response.body;
        if (!blob) {
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'خطأ' : 'Erreur',
            detail: this.isAr() ? 'الملف غير متوفر' : 'Document introuvable ou non disponible.'
          });
          return;
        }
        this.downloadBlob(blob, doc, response.headers.get('content-disposition'));
      },
      error: (err) => {
        console.error('Failed to download document:', err);
        const detail = err.status === 404
          ? (this.isAr() ? 'الوثيقة غير موجودة أو غير متوفرة.' : 'Document introuvable ou non disponible.')
          : (this.isAr() ? 'تعذر تحميل الوثيقة.' : 'Impossible de télécharger le document.');
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ' : 'Erreur',
          detail: detail
        });
      }
    });
  }

  private downloadBlob(blob: Blob, doc: PieceJointeDto, contentDisposition: string | null) {
    let filename = doc.name || `${doc.code || 'document'}`;
    if (contentDisposition) {
      const filenameRegex = /filename[^;=\n]*=((['"]).*?\2|[^;\n]*)/;
      const matches = filenameRegex.exec(contentDisposition);
      if (matches != null && matches[1]) {
        filename = matches[1].replace(/['"]/g, '');
      }
    }
    const fileURL = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.href = fileURL;
    link.download = filename;
    link.style.visibility = 'hidden';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    setTimeout(() => URL.revokeObjectURL(fileURL), 100);
  }

  previewFacilityCommitment(): void {
    const demandeId = this.demande()?.id;
    const doc = this.facilityPayment()?.commitmentDocument;
    if (!demandeId || !doc?.isAvailable) {
      return;
    }

    if (this.previewingCommitment()) {
      return;
    }

    this.previewingCommitment.set(true);
    this.previewLoading = true;

    this.branchementService.getFacilityCommitmentDocument(demandeId, false).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.previewingCommitment.set(false);
        this.previewLoading = false;
      })
    ).subscribe({
      next: (response) => {
        const blob = response.body;
        if (!blob || blob.size === 0) {
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'المعاينة غير متاحة' : 'Aperçu indisponible',
            detail: this.isAr() ? 'تعذر فتح الوثيقة.' : "Impossible d'ouvrir le document."
          });
          return;
        }

        this.clearPreviewResources();

        this.previewObjectUrl = URL.createObjectURL(blob);
        this.previewSafeUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.previewObjectUrl);
        this.previewUrl = this.previewSafeUrl;

        this.previewMimeType = blob.type || doc.contentType || 'application/pdf';
        this.previewFileName = this.extractFileName(response) || doc.fileName || 'engagement.pdf';

        this.previewDocumentLabel = this.isAr()
          ? 'رسالة الالتزام الموقعة'
          : "Lettre d'engagement signée";

        this.previewDoc = null;

        queueMicrotask(() => {
          this.previewVisible = true;
        });
      },
      error: (err) => {
        console.error('Failed to preview facility commitment:', err);
        this.closePreview();
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'المعاينة غير متاحة' : 'Aperçu indisponible',
          detail: this.isAr() ? 'تعذر فتح الوثيقة.' : "Impossible d'ouvrir le document."
        });
      }
    });
  }

  downloadFacilityCommitment(): void {
    const demandeId = this.demande()?.id;
    const doc = this.facilityPayment()?.commitmentDocument;
    if (!demandeId || !doc?.isAvailable) {
      return;
    }

    if (this.downloadingCommitment()) {
      return;
    }

    this.downloadingCommitment.set(true);

    this.branchementService.getFacilityCommitmentDocument(demandeId, true).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.downloadingCommitment.set(false);
      })
    ).subscribe({
      next: (response) => {
        const blob = response.body;
        if (!blob) {
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'خطأ' : 'Erreur',
            detail: this.isAr() ? 'الملف غير متوفر' : 'Document introuvable ou non disponible.'
          });
          return;
        }

        const filename = this.extractFileName(response) || doc.fileName || 'engagement.pdf';
        const fileURL = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = fileURL;
        link.download = filename;
        link.style.visibility = 'hidden';
        document.body.appendChild(link);
        link.click();
        document.body.removeChild(link);
        setTimeout(() => URL.revokeObjectURL(fileURL), 100);
      },
      error: (err) => {
        console.error('Failed to download commitment letter:', err);
        const detail = err.status === 404
          ? (this.isAr() ? 'الوثيقة غير موجودة أو غير متوفرة.' : 'Document introuvable ou non disponible.')
          : (this.isAr() ? 'تعذر تحميل الوثيقة.' : 'Impossible de télécharger le document.');
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ في التحميل' : 'Erreur de téléchargement',
          detail: detail
        });
      }
    });
  }

  // --- LABELS & STYLE RESOLVERS ---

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

  getStatusLabel(statut?: string): string {
    return this.translate.instant(getBranchementStatusLabelKey(statut));
  }

  getSeverity(statut?: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | undefined {
    const sev = getBranchementStatusSeverity(statut);
    return sev === 'contrast' ? 'info' : (sev === 'secondary' ? 'secondary' : sev);
  }

  getBadgeClass(statut?: string): string {
    const sev = getBranchementStatusSeverity(statut);
    switch (sev) {
      case 'success':
        return 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/20';
      case 'warn':
        return 'bg-amber-500/10 text-amber-600 dark:text-amber-400 border border-amber-500/20';
      case 'danger':
        return 'bg-rose-500/10 text-rose-600 dark:text-rose-400 border border-rose-500/20';
      case 'info':
      case 'contrast':
        return 'bg-sky-500/10 text-sky-600 dark:text-sky-400 border border-sky-500/20';
      default:
        return 'bg-gray-100 text-gray-800 dark:bg-zinc-800 dark:text-zinc-300 border border-zinc-700';
    }
  }

  getDocBadgeClass(status?: string): string {
    const sev = getDocumentStatusSeverity(status);
    switch (sev) {
      case 'success':
        return 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/20';
      case 'warn':
        return 'bg-amber-500/10 text-amber-600 dark:text-amber-400 border border-amber-500/20';
      case 'danger':
        return 'bg-rose-500/10 text-rose-600 dark:text-rose-400 border border-rose-500/20';
      case 'info':
      case 'contrast':
        return 'bg-sky-500/10 text-sky-600 dark:text-sky-400 border border-sky-500/20';
      default:
        return 'bg-gray-100 text-gray-800 dark:bg-zinc-800 dark:text-zinc-300 border border-zinc-700';
    }
  }

  getPayBadgeClass(status?: string): string {
    const sev = getPaymentStatusSeverity(status);
    switch (sev) {
      case 'success':
        return 'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400 border border-emerald-500/20';
      case 'warn':
        return 'bg-amber-500/10 text-amber-600 dark:text-amber-400 border border-amber-500/20';
      case 'danger':
        return 'bg-rose-500/10 text-rose-600 dark:text-rose-400 border border-rose-500/20';
      case 'info':
      case 'contrast':
        return 'bg-sky-500/10 text-sky-600 dark:text-sky-400 border border-sky-500/20';
      default:
        return 'bg-gray-100 text-gray-800 dark:bg-zinc-800 dark:text-zinc-300 border border-zinc-700';
    }
  }

  getDocStatusLabel(status?: string): string {
    return getDocumentStatusLabel(status, this.isAr());
  }

  getPayStatusLabel(status?: string): string {
    return getPaymentStatusLabel(status, this.isAr());
  }

  getFileIconClass(mimeType?: string): string {
    if (!mimeType) return 'pi-file';
    if (mimeType.includes('pdf')) return 'pi-file-pdf text-red-500';
    if (mimeType.includes('image') || mimeType.includes('jpg') || mimeType.includes('png')) return 'pi-image text-blue-500';
    return 'pi-file';
  }

  formatBytes(bytes?: number, decimals = 2) {
    if (!bytes) return '0 Bytes';
    const k = 1024;
    const dm = decimals < 0 ? 0 : decimals;
    const sizes = ['Bytes', 'Ko', 'Mo', 'Go'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(dm)) + ' ' + sizes[i];
  }

  normalizeDocumentStage(doc: PieceJointeDto): string {
    if (doc.stage) {
      return doc.stage.toUpperCase();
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

  isInitialDocument(doc: PieceJointeDto): boolean {
    return this.normalizeDocumentStage(doc) === 'INITIAL';
  }

  isAfterSurveyDocument(doc: PieceJointeDto): boolean {
    return this.normalizeDocumentStage(doc) === 'AFTER_SURVEY';
  }

  isComplementDocument(doc: PieceJointeDto): boolean {
    return this.normalizeDocumentStage(doc) === 'COMPLEMENT';
  }

  get piecesJointesInitiales(): PieceJointeDto[] {
    const list = this.demande()?.piecesJointes;
    if (!list) return [];
    return list.filter(doc =>
      doc.uploaded && this.isInitialDocument(doc)
    );
  }

  isPaid(): boolean {
    const d = this.demande();
    if (!d) return false;
    return d.statutPaiement === 'PAID' || d.etat === '10' || (d.statut || '').toLowerCase().includes('paiement confirmé') || d.etat === '3';
  }

  canRequestVoirie(): boolean {
    const d = this.demande();
    if (!d) return false;
    const vStatus = (d.statutVoirie || '').toUpperCase();
    return this.isPaid() && (!vStatus || vStatus === 'NON_REQUISE');
  }

  canManageVoirie(): boolean {
    const d = this.demande();
    if (!d) return false;
    const vStatus = (d.statutVoirie || '').toUpperCase();
    return this.isPaid() || vStatus === 'REQUISE' || vStatus === 'SOUMISE' || vStatus === 'VALIDEE' || vStatus === 'REFUSEE';
  }

  getVoirieBadgeLabel(status?: string): string {
    return getVoirieStatusLabel(status, this.isAr());
  }

  getVoirieBadgeSeverity(status?: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast' {
    return getVoirieStatusSeverity(status);
  }

  onDemanderVoirie() {
    const id = this.demande()?.id;
    if (!id) return;

    this.confirmationService.confirm({
      header: this.translate.instant('gestion_branchements.dlg_demander_voirie_title'),
      message: this.translate.instant('gestion_branchements.dlg_demander_voirie_confirm'),
      icon: 'pi pi-send',
      acceptLabel: this.isAr() ? 'تأكيد الطلب' : 'Confirmer la demande',
      rejectLabel: this.translate.instant('btn_annuler') || 'Annuler',
      acceptButtonStyleClass: 'p-button-info rounded-xl font-bold text-xs',
      rejectButtonStyleClass: 'p-button-outlined p-button-secondary rounded-xl font-bold text-xs mr-2 ml-2',
      accept: () => {
        this.isSubmittingVoirie.set(true);
        this.branchementService.demanderVoirie(id)
          .pipe(
            takeUntilDestroyed(this.destroyRef),
            finalize(() => this.isSubmittingVoirie.set(false))
          )
          .subscribe({
            next: (res) => {
              this.messageService.add({
                severity: 'success',
                summary: this.translate.instant('toast_success') || 'Succès',
                detail: res?.message || (this.isAr() ? 'تم طلب ترخيص إشغال الطريق بنجاح.' : 'Autorisation de voirie demandée avec succès.')
              });
              this.loadDemande(true);
            },
            error: (err) => {
              this.messageService.add({
                severity: 'error',
                summary: this.translate.instant('toast_error') || 'Erreur',
                detail: err?.error?.message || (this.isAr() ? 'فشل طلب ترخيص إشغال الطريق.' : 'Échec de la demande d\'autorisation de voirie.')
              });
            }
          });
      }
    });
  }

  onValiderVoirie() {
    const id = this.demande()?.id;
    if (!id) return;

    this.confirmationService.confirm({
      header: this.translate.instant('gestion_branchements.dlg_valider_voirie_title'),
      message: this.translate.instant('gestion_branchements.dlg_valider_voirie_confirm'),
      icon: 'pi pi-check-circle',
      acceptLabel: this.isAr() ? 'تأكيد المصادقة' : 'Valider l\'autorisation',
      rejectLabel: this.translate.instant('btn_annuler') || 'Annuler',
      acceptButtonStyleClass: 'p-button-success rounded-xl font-bold text-xs',
      rejectButtonStyleClass: 'p-button-outlined p-button-secondary rounded-xl font-bold text-xs mr-2 ml-2',
      accept: () => {
        this.isSubmittingVoirie.set(true);
        this.branchementService.validerVoirie(id)
          .pipe(
            takeUntilDestroyed(this.destroyRef),
            finalize(() => this.isSubmittingVoirie.set(false))
          )
          .subscribe({
            next: (res) => {
              this.messageService.add({
                severity: 'success',
                summary: this.translate.instant('toast_success') || 'Succès',
                detail: res?.message || (this.isAr() ? 'تمت المصادقة على ترخيص إشغال الطريق بنجاح.' : 'Autorisation de voirie validée avec succès.')
              });
              this.loadDemande(true);
            },
            error: (err) => {
              this.messageService.add({
                severity: 'error',
                summary: this.translate.instant('toast_error') || 'Erreur',
                detail: err?.error?.message || (this.isAr() ? 'فشلت المصادقة على ترخيص إشغال الطريق.' : 'Échec de la validation de l\'autorisation de voirie.')
              });
            }
          });
      }
    });
  }

  openRefuserVoirieDialog() {
    this.refuserVoirieForm = { motif: '', commentaire: '', error: '' };
    this.refuserVoirieDialogVisible = true;
  }

  submitRefuserVoirie() {
    const id = this.demande()?.id;
    if (!id) return;

    const motif = this.refuserVoirieForm.motif.trim();
    if (!motif) {
      this.refuserVoirieForm.error = this.translate.instant('gestion_branchements.dlg_refuser_voirie_required_err');
      return;
    }

    this.isSubmittingVoirie.set(true);
    this.branchementService.refuserVoirie(id, motif, this.refuserVoirieForm.commentaire?.trim())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSubmittingVoirie.set(false))
      )
      .subscribe({
        next: (res) => {
          this.refuserVoirieDialogVisible = false;
          this.messageService.add({
            severity: 'warn',
            summary: this.isAr() ? 'تم الرفض' : 'Refus enregistré',
            detail: res?.message || (this.isAr() ? 'تم رفض ترخيص إشغال الطريق.' : 'L\'autorisation de voirie a été refusée.')
          });
          this.loadDemande(true);
        },
        error: (err) => {
          this.refuserVoirieForm.error = err?.error?.message || (this.isAr() ? 'حدث خطأ أثناء رفض الترخيص.' : 'Erreur lors du refus de l\'autorisation de voirie.');
        }
      });
  }

  get isAfterSurveyStageActive(): boolean {
    const demand = this.demande();
    if (!demand) return false;
    const vStatus = (demand.statutVoirie || '').toUpperCase();
    return vStatus === 'REQUISE' || vStatus === 'SOUMISE' || vStatus === 'VALIDEE' || vStatus === 'REFUSEE';
  }

  get piecesJointesAfterSurvey(): PieceJointeDto[] {
    const list = this.demande()?.piecesJointes || [];
    let docs = list.filter(doc => this.isAfterSurveyDocument(doc));
    const demand = this.demande();
    const vStatus = (demand?.statutVoirie || '').toUpperCase();
    const hasVoirieActive = vStatus === 'REQUISE' || vStatus === 'SOUMISE' || vStatus === 'VALIDEE' || vStatus === 'REFUSEE';

    if (!hasVoirieActive) {
      docs = docs.filter(doc => (doc.code || '').toUpperCase() !== 'DEMANDE_VOIRIE' || doc.uploaded);
    }

    const hasVoirieDoc = docs.some(d => (d.code || '').toUpperCase() === 'DEMANDE_VOIRIE');

    if (hasVoirieActive && !hasVoirieDoc) {
      const syntheticVoirieDoc: PieceJointeDto = {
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

  get piecesJointesComplementaires(): PieceJointeDto[] {
    const list = this.demande()?.piecesJointes;
    if (!list) return [];
    return list.filter(doc =>
      this.isComplementDocument(doc)
    );
  }
}
