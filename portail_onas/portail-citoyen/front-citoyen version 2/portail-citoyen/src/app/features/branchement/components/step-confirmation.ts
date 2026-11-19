import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { CardModule } from 'primeng/card';
import { DialogModule } from 'primeng/dialog';
import { CheckboxModule } from 'primeng/checkbox';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { BranchementStore } from '../store/branchement.store';
import { PieceJointeMeta } from '../models/branchement.models';
import { LanguageService } from '../../../core/services/language.service';
import {
  isLotissement,
  requiresSonedeReference
} from '../rules/branchements.rules';

@Component({
  selector: 'app-step-confirmation',
  standalone: true,
  imports: [CommonModule, TranslateModule, CardModule, DialogModule, CheckboxModule, FormsModule],
  template: `
    <div class="flex flex-col gap-6 w-full max-w-4xl mx-auto">
      
      <!-- Page Header -->
      <div class="flex flex-col gap-2 border-b border-slate-100 dark:border-zinc-800 pb-4 text-start">
        <h3 class="text-lg font-black text-onas-text-title">
          {{ 'branchement.recap.title' | translate }}
        </h3>
        <p class="text-xs text-onas-text-muted">
          {{ 'branchement.recap.subtitle' | translate }}
        </p>
      </div>

      <!-- Draft Number / Status Banner -->
      @if (store.draftNumber()) {
        <div class="bg-blue-50/50 dark:bg-blue-950/20 border border-blue-100 dark:border-blue-900/50 rounded-2xl p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4 text-start">
          <div class="flex items-center gap-3">
            <div class="w-10 h-10 rounded-xl bg-blue-500/10 text-blue-600 dark:text-blue-400 dark:bg-blue-500/10 flex items-center justify-center">
              <i class="pi pi-file text-base"></i>
            </div>
            <div class="flex flex-col">
              <span class="text-[10px] font-black text-blue-500 dark:text-blue-400 uppercase tracking-widest">
                Numéro de Demande
              </span>
              <span class="text-base font-black text-slate-800 dark:text-white">
                {{ store.draftNumber() }}
              </span>
            </div>
          </div>
          <div class="flex items-center gap-2">
            <span class="text-[10px] px-3 py-1.5 rounded-full font-bold uppercase tracking-wider bg-amber-500/10 text-amber-600 dark:text-amber-400">
              {{ 'En attente de pièces jointes' }}
            </span>
          </div>
        </div>
      }

      <!-- Final Verification Warning Banner -->
      <div class="bg-amber-50/50 dark:bg-amber-950/25 border border-amber-200 dark:border-amber-900/50 rounded-2xl p-5 flex items-start gap-4 text-start animate-fadein">
        <div class="w-10 h-10 rounded-xl bg-amber-500/10 text-amber-600 dark:text-amber-400 flex items-center justify-center flex-shrink-0">
          <i class="pi pi-exclamation-triangle text-lg"></i>
        </div>
        <div class="flex flex-col gap-1">
          <h4 class="text-sm font-bold text-amber-800 dark:text-amber-400">
            {{ 'branchement.recap.warning_title' | translate }}
          </h4>
          <p class="text-xs text-amber-700 dark:text-amber-300/80 leading-relaxed">
            {{ 'branchement.recap.warning_text' | translate }}
          </p>
        </div>
      </div>

      <!-- Information Cards Grid -->
      <div class="grid grid-cols-1 md:grid-cols-2 gap-6">
        
        <!-- Nature / Demande Card -->
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 shadow-sm flex flex-col gap-4">
          <div class="flex items-center gap-3 border-b border-slate-100 dark:border-zinc-800 pb-3">
            <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center">
              <i class="pi pi-tag text-base"></i>
            </div>
            <div class="flex flex-col text-start">
              <h4 class="font-bold text-[10px] text-slate-400 dark:text-zinc-500 uppercase tracking-widest">
                {{ 'branchement.nature.label' | translate }}
              </h4>
              <span class="text-sm font-bold text-onas-text-title">
                Type de raccordement
              </span>
            </div>
          </div>
          <div class="flex flex-col gap-2 text-start text-xs">
            <div class="flex flex-col gap-0.5">
              <span class="text-onas-text-muted">Nature de la demande</span>
              <span class="font-bold text-[#09549e] dark:text-[#226a7b]">{{ getNatureLabel() | translate }}</span>
            </div>

            @if (showSonede) {
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">Option SONEDE</span>
                <span class="font-bold text-onas-text-title">
                  {{ data.optionSonede === 'EXISTANT' ? ('branchement.sonede_option.existant' | translate) : ('branchement.sonede_option.pas_de_branchement' | translate) }}
                </span>
              </div>
              @if (data.optionSonede === 'EXISTANT') {
                <div class="flex flex-col gap-0.5">
                  <span class="text-onas-text-muted">{{ 'branchement.adresse.ref_sonede' | translate }}</span>
                  <span class="font-bold text-onas-text-title">{{ data.referenceSonede }}</span>
                </div>
              }
            }

            @if (showLotissement) {
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'branchement.adresse.ref_lot' | translate }}</span>
                <span class="font-bold text-onas-text-title">{{ data.referenceLotissement }}</span>
              </div>
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">{{ 'branchement.adresse.nb_lots' | translate }}</span>
                <span class="font-bold text-onas-text-title">{{ data.nombreLots }}</span>
              </div>
            }
          </div>
        </div>

        <!-- Client Card -->
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 shadow-sm flex flex-col gap-4">
          <div class="flex items-center gap-3 border-b border-slate-100 dark:border-zinc-800 pb-3">
            <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center">
              <i class="pi pi-user text-base"></i>
            </div>
            <div class="flex flex-col text-start">
              <h4 class="font-bold text-[10px] text-slate-400 dark:text-zinc-500 uppercase tracking-widest">
                Demandeur
              </h4>
              <span class="text-sm font-bold text-onas-text-title">
                {{ 'branchement.client.title' | translate }}
              </span>
            </div>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs">
            <div class="flex flex-col gap-0.5 text-start">
              <span class="text-onas-text-muted">{{ 'branchement.client.applicant_full_name' | translate }}</span>
              <span class="font-bold text-onas-text-title">{{ data.demandeur || (data.prenom + ' ' + data.nom) }}</span>
            </div>
            <div class="flex flex-col gap-0.5 text-start">
              <span class="text-onas-text-muted">{{ 'branchement.client.cin' | translate }}</span>
              <span class="font-bold text-onas-text-title">{{ data.cin }}</span>
            </div>
            <div class="flex flex-col gap-0.5 text-start">
              <span class="text-onas-text-muted">{{ 'branchement.client.phone' | translate }}</span>
              <span class="font-bold text-onas-text-title">{{ data.telephone }}</span>
            </div>
            <div class="flex flex-col gap-0.5 text-start">
              <span class="text-onas-text-muted">{{ 'branchement.client.email' | translate }}</span>
              <span class="font-bold text-onas-text-title truncate" [title]="data.email">{{ data.email }}</span>
            </div>
            @if ((data.optionSonede === 'EXISTANT' || data.referenceSonede || data.proprietaire) && data.proprietaire) {
              <div class="flex flex-col gap-0.5 text-start col-span-1 sm:col-span-2">
                <span class="text-onas-text-muted">{{ 'branchement.client.sonede_owner' | translate }}</span>
                <span class="font-bold text-onas-text-title">{{ data.proprietaire }}</span>
              </div>
            }
          </div>
        </div>

        <!-- Adresse Card -->
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 shadow-sm flex flex-col gap-4">
          <div class="flex items-center gap-3 border-b border-slate-100 dark:border-zinc-800 pb-3">
            <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center">
              <i class="pi pi-map-marker text-base"></i>
            </div>
            <div class="flex flex-col text-start">
              <h4 class="font-bold text-[10px] text-slate-400 dark:text-zinc-500 uppercase tracking-widest">
                Localisation
              </h4>
              <span class="text-sm font-bold text-onas-text-title">
                {{ 'branchement.adresse.title' | translate }}
              </span>
            </div>
          </div>
          <div class="grid grid-cols-1 gap-3 text-xs text-start">
            <div class="flex flex-col gap-0.5">
              <span class="text-onas-text-muted">{{ 'branchement.adresse.label' | translate }}</span>
              <span class="font-bold text-onas-text-title">{{ data.adresse }}</span>
            </div>
            <div class="flex flex-col gap-0.5">
              <span class="text-onas-text-muted">{{ 'branchement.adresse.zip' | translate }}</span>
              <span class="font-bold text-onas-text-title">{{ data.codePostal }}</span>
            </div>
            @if (data.codeArrondissement) {
              <div class="flex flex-col gap-0.5">
                <span class="text-onas-text-muted">Arrondissement</span>
                <span class="font-bold text-onas-text-title">{{ data.codeArrondissement }}</span>
              </div>
            }
          </div>
        </div>

        <!-- Travaux Card -->
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 shadow-sm flex flex-col gap-4">
          <div class="flex items-center gap-3 border-b border-slate-100 dark:border-zinc-800 pb-3">
            <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center">
              <i class="pi pi-cog text-base"></i>
            </div>
            <div class="flex flex-col text-start">
              <h4 class="font-bold text-[10px] text-slate-400 dark:text-zinc-500 uppercase tracking-widest">
                Catégorie & Travaux
              </h4>
              <span class="text-sm font-bold text-onas-text-title">
                {{ 'branchement.works.title' | translate }}
              </span>
            </div>
          </div>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-3 text-xs text-start">
            <div class="flex flex-col gap-0.5">
              <span class="text-onas-text-muted">{{ 'branchement.works.cat' | translate }}</span>
              <span class="font-bold text-onas-text-title">{{ getCategoryLabel() | translate }}</span>
            </div>
            <div class="flex flex-col gap-0.5">
              <span class="text-onas-text-muted">{{ 'branchement.works.exec' | translate }}</span>
              <span class="font-bold text-[#09549e] dark:text-[#226a7b]">{{ getExecutionLabel() | translate }}</span>
            </div>
          </div>
        </div>

        <!-- Pièces Jointes Card (Full Width) -->
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 shadow-sm col-span-1 md:col-span-2 flex flex-col gap-4">
          <div class="flex items-center gap-3 border-b border-slate-100 dark:border-zinc-800 pb-3">
            <div class="w-10 h-10 rounded-xl bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center">
              <i class="pi pi-file-pdf text-base"></i>
            </div>
            <div class="flex flex-col text-start">
              <h4 class="font-bold text-[10px] text-slate-400 dark:text-zinc-500 uppercase tracking-widest">
                Pièces jointes
              </h4>
              <span class="text-sm font-bold text-onas-text-title">
                {{ 'branchement.recap.uploaded_files' | translate }}
              </span>
            </div>
          </div>
          <div class="flex flex-col gap-2">
            @if (data.piecesJointes && uploadedDocs.length > 0) {
              @for (file of uploadedDocs; track file.code) {
                <div class="flex items-center justify-between p-3 bg-slate-50 dark:bg-zinc-950 rounded-xl border border-slate-100 dark:border-zinc-900 text-xs gap-4">
                  <div class="flex items-center gap-2 text-start truncate">
                    <i class="pi pi-file-pdf text-rose-500 text-sm flex-shrink-0"></i>
                    <div class="flex flex-col truncate">
                      <span class="font-bold text-onas-text-title truncate">{{ getPieceLabel(file) }}</span>
                      <div class="flex items-center flex-wrap gap-2 mt-0.5">
                        <span class="text-[10px] text-slate-400 truncate max-w-[150px] sm:max-w-xs">{{ file.name }}</span>
                        @if (file.file) {
                          <span class="px-1.5 py-0.5 rounded bg-amber-50 dark:bg-amber-950/30 text-amber-600 dark:text-amber-400 font-bold text-[8px] tracking-wider uppercase border border-amber-100 dark:border-amber-900/50 flex-shrink-0">Prêt à être envoyé</span>
                        } @else {
                          <span class="px-1.5 py-0.5 rounded bg-emerald-50 dark:bg-emerald-950/30 text-emerald-600 dark:text-emerald-400 font-bold text-[8px] tracking-wider uppercase border border-emerald-100 dark:border-emerald-900/50 flex-shrink-0">Envoyé</span>
                        }
                      </div>
                    </div>
                  </div>
                  <div class="flex items-center gap-3 flex-shrink-0">
                    @if (file.size) {
                      <span class="text-[10px] text-slate-400 font-mono">{{ getFileSize(file.size) }}</span>
                    }
                    <button type="button" 
                      (click)="previewFile(file); $event.stopPropagation()"
                      class="border border-slate-200 dark:border-zinc-800 hover:border-[#09549e] hover:text-[#09549e] dark:hover:border-[#226a7b] dark:hover:text-[#226a7b] text-onas-text-title font-bold text-[10px] px-3 py-1.5 rounded-lg transition-all flex items-center gap-1.5 cursor-pointer active:scale-95">
                      <i class="pi pi-eye text-[10px]"></i>
                      <span>{{ 'btn_visualiser' | translate }}</span>
                    </button>
                  </div>
                </div>
              }
            } @else {
              <span class="text-xs text-rose-500 py-2 text-start">Aucun document téléchargé.</span>
            }
          </div>
        </div>

      </div>

      <!-- Certification Block -->
      <div class="p-6 bg-slate-50 dark:bg-zinc-950/40 border border-slate-200 dark:border-zinc-800 rounded-2xl flex flex-col gap-4 text-start mt-2">
        <div class="flex items-center gap-3">
          <p-checkbox 
            [(ngModel)]="isCertified" 
            [binary]="true" 
            inputId="certify"
            (onChange)="onCertificationChange($event.checked)"
            styleClass="w-5 h-5">
          </p-checkbox>
          <label for="certify" class="text-xs font-semibold text-onas-text-title cursor-pointer select-none">
            {{ 'branchement.recap.certify_checkbox' | translate }}
          </label>
        </div>
        <div class="flex flex-col gap-1 border-t border-slate-100 dark:border-zinc-800/80 pt-3 text-[11px] text-onas-text-muted leading-relaxed">
          <p>{{ 'branchement.recap.certify_desc_1' | translate }}</p>
          <p class="font-bold text-rose-500/90 dark:text-rose-400/90">{{ 'branchement.recap.certify_desc_2' | translate }}</p>
        </div>
      </div>

      <!-- Document Preview Modal -->
      <p-dialog 
        [(visible)]="displayPreviewDialog" 
        [header]="previewTitle"
        [modal]="true" 
        [closeOnEscape]="true"
        [dismissableMask]="true"
        [draggable]="false"
        [resizable]="false"
        (onHide)="onHidePreview()"
        (onShow)="onShowPreview($event)"
        styleClass="w-full max-w-4xl mx-4 md:mx-auto border border-onas-border-card shadow-2xl rounded-2xl overflow-hidden"
        contentStyleClass="p-0 bg-onas-bg-card flex flex-col items-center justify-center min-h-[300px] max-h-[75vh]"
        headerStyleClass="bg-onas-bg-card border-b border-onas-border-card p-4 font-bold text-sm text-onas-text-title">
        
        <!-- Loading state -->
        @if (isLoadingPreview) {
          <div class="flex flex-col items-center justify-center gap-4 py-20 w-full">
            <i class="pi pi-spin pi-spinner text-3xl text-blue-600 dark:text-[#226a7b]"></i>
            <span class="text-xs text-onas-text-muted">{{ 'common.loading' | translate }}</span>
          </div>
        } @else {
          <!-- Empty state -->
          @if (!previewUrl || previewType === 'other') {
            <div class="flex flex-col items-center justify-center gap-4 py-20 px-6 text-center w-full">
              <div class="w-16 h-16 rounded-full bg-slate-100 dark:bg-zinc-800 text-slate-400 flex items-center justify-center">
                <i class="pi pi-file text-2xl"></i>
              </div>
              <div class="flex flex-col gap-1">
                <span class="text-sm font-bold text-onas-text-title">{{ 'branchement.recap.preview_unavailable_title' | translate }}</span>
                <span class="text-xs text-onas-text-muted">{{ 'branchement.recap.preview_unavailable_desc' | translate }}</span>
              </div>
            </div>
          }

          <!-- Image support -->
          @if (previewUrl && previewType === 'image') {
            <div class="w-full p-4 overflow-auto flex justify-center items-center">
              <img [src]="previewUrl" alt="Aperçu du document" class="max-w-full max-h-[60vh] object-contain rounded-lg shadow" />
            </div>
          }

          <!-- PDF support -->
          @if (previewUrl && previewType === 'pdf') {
            <div class="w-full h-[65vh] p-0 flex">
              <iframe [src]="safePreviewUrl" class="w-full h-full border-0" title="Aperçu PDF"></iframe>
            </div>
          }
        }
      </p-dialog>

    </div>
  `
})
export class StepConfirmationComponent implements OnInit {
  protected store = inject(BranchementStore);
  private sanitizer = inject(DomSanitizer);
  private languageService = inject(LanguageService);

  isCertified = false;

  // Preview state
  previewUrl: string | null = null;
  safePreviewUrl: SafeResourceUrl | null = null;
  previewType: 'image' | 'pdf' | 'other' | null = null;
  previewTitle: string = '';
  displayPreviewDialog = false;
  isLoadingPreview = false;
  private triggerElement: HTMLElement | null = null;

  get data() {
    return this.store.formData();
  }

  get uploadedDocs(): PieceJointeMeta[] {
    return (this.data.piecesJointes || []).filter(f => f.uploaded && (!f.stage || f.stage.toUpperCase() === 'INITIAL'));
  }

  get showSonede(): boolean {
    return this.data.nature === 'SIMPLE_BRANCHEMENT';
  }

  get showLotissement(): boolean {
    return isLotissement(this.data.nature);
  }

  ngOnInit() {
    this.store.updateStepValidity(2, this.isCertified);
  }

  onCertificationChange(checked: boolean) {
    this.isCertified = checked;
    this.store.updateStepValidity(2, checked);
  }

  getNatureLabel(): string {
    const nature = this.data.nature;
    switch (nature) {
      case 'SIMPLE_BRANCHEMENT': return 'branchement.nature.premier';
      case 'LOTISSEMENT': return 'branchement.nature.lotissement';
      default: return '';
    }
  }

  getCategoryLabel(): string {
    const cat = this.data.categorie;
    return `branchement.cat_list.${cat?.toLowerCase() || 'particulier_domestique'}`;
  }

  getExecutionLabel(): string {
    const exec = this.data.execution;
    return exec === 'ONAS' ? 'branchement.works.exec_onas' : 'branchement.works.exec_client';
  }

  getPieceLabel(piece: PieceJointeMeta): string {
    const isAr = this.languageService.currentLang() === 'ar';
    return isAr ? (piece.libelleAr || piece.code) : (piece.libelle || piece.code);
  }

  getFileSize(size?: number): string {
    if (!size) return '';
    const kb = size / 1024;
    return kb > 1024 ? `${(kb / 1024).toFixed(1)} Mo` : `${kb.toFixed(0)} Ko`;
  }

  previewFile(piece: PieceJointeMeta) {
    if (!piece.file && piece.filePath) {
      // If we don't have the File object but we have the filePath, load from the server dynamically
      this.isLoadingPreview = true;
      this.previewTitle = piece.name;

      const serverUrl = piece.filePath;
      this.previewUrl = serverUrl;
      this.safePreviewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(serverUrl);

      const ext = piece.name?.split('.').pop()?.toLowerCase();
      if (ext === 'pdf') {
        this.previewType = 'pdf';
      } else if (ext === 'png' || ext === 'jpg' || ext === 'jpeg') {
        this.previewType = 'image';
      } else {
        this.previewType = 'other';
      }

      this.displayPreviewDialog = true;

      setTimeout(() => {
        this.isLoadingPreview = false;
      }, 300);
      return;
    }

    if (!piece.file) {
      this.previewUrl = null;
      this.safePreviewUrl = null;
      this.previewType = 'other';
      this.previewTitle = piece.name || this.getPieceLabel(piece);
      this.displayPreviewDialog = true;
      return;
    }

    this.isLoadingPreview = true;
    this.previewTitle = piece.name;
    const fileType = piece.file.type || '';

    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
    }

    const objectUrl = URL.createObjectURL(piece.file);
    this.previewUrl = objectUrl;
    this.safePreviewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(objectUrl);

    if (fileType.startsWith('image/')) {
      this.previewType = 'image';
    } else if (fileType === 'application/pdf') {
      this.previewType = 'pdf';
    } else {
      this.previewType = 'other';
    }

    this.displayPreviewDialog = true;

    setTimeout(() => {
      this.isLoadingPreview = false;
    }, 450);
  }

  closePreview() {
    this.displayPreviewDialog = false;
    if (this.previewUrl) {
      URL.revokeObjectURL(this.previewUrl);
      this.previewUrl = null;
    }
    this.safePreviewUrl = null;
    this.previewType = null;
  }

  onShowPreview(event: any) {
    this.triggerElement = document.activeElement as HTMLElement;
  }

  onHidePreview() {
    this.closePreview();
    if (this.triggerElement) {
      this.triggerElement.focus();
    }
  }
}
