import { Component, inject, OnInit, effect } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { MessageModule } from 'primeng/message';
import { ButtonModule } from 'primeng/button';
import { BranchementStore } from '../store/branchement.store';
import { PieceJointeMeta } from '../models/branchement.models';
import { LanguageService } from '../../../core/services/language.service';
import { MessageService } from 'primeng/api';

@Component({
  selector: 'app-step-pieces-jointes',
  standalone: true,
  imports: [CommonModule, TranslateModule, MessageModule, ButtonModule],
  template: `
    <div class="flex flex-col gap-6 w-full max-w-2xl mx-auto relative">
      
      <!-- Loading Overlay -->
      @if (store.apiLoading()) {
        <div class="absolute inset-0 bg-white/50 dark:bg-zinc-950/50 backdrop-blur-[1px] z-10 flex items-center justify-center rounded-2xl">
          <div class="flex flex-col items-center gap-2">
            <i class="pi pi-spin pi-spinner text-2xl text-[#09549e] dark:text-[#226a7b]"></i>
            <span class="text-xs font-bold text-onas-text-muted">Traitement du fichier...</span>
          </div>
        </div>
      }

      <div class="flex flex-col gap-2 border-b border-slate-100 dark:border-zinc-800 pb-4 text-start">
        <h3 class="text-lg font-black text-onas-text-title">
          {{ 'branchement.pieces.title' | translate }}
        </h3>
        <p class="text-xs text-onas-text-muted">
          {{ 'branchement.pieces.description' | translate }}
        </p>
      </div>

      <!-- Documents List (Dynamic from Backend Reference Configs) -->
      <div class="flex flex-col gap-4">
        @for (doc of documentsList; track doc.code) {
          <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-5 flex flex-col sm:flex-row sm:items-center justify-between gap-4 transition-all hover:shadow-sm">
            
            <!-- Document Info -->
            <div class="flex items-start gap-3 text-start truncate">
              <div class="w-10 h-10 rounded-xl flex items-center justify-center flex-shrink-0"
                [ngClass]="{
                  'bg-emerald-500/10 text-emerald-600 dark:text-emerald-400': doc.uploaded,
                  'bg-slate-100 dark:bg-zinc-800 text-slate-400': !doc.uploaded
                }">
                <i [class]="doc.uploaded ? 'pi pi-file-pdf text-lg' : 'pi pi-upload text-base'"></i>
              </div>
              <div class="flex flex-col gap-0.5 truncate">
                <span class="text-xs font-black text-onas-text-title truncate" [title]="getDocLabel(doc)">
                  {{ getDocLabel(doc) }}
                  @if (doc.required) {
                    <span class="text-rose-500 font-bold">*</span>
                  }
                </span>
                
                @if (doc.uploaded) {
                  <span class="text-[10px] text-emerald-600 dark:text-emerald-400 font-bold flex items-center gap-1 truncate" [title]="doc.name">
                    <i class="pi pi-check text-[8px]"></i>
                    {{ doc.name }} @if (doc.size) { ({{ getFileSize(doc.size) }}) }
                  </span>
                } @else {
                  <span class="text-[10px] text-slate-400 dark:text-zinc-500 uppercase font-bold tracking-wider">
                    {{ doc.required ? ('branchement.pieces.required' | translate) : 'Facultatif' }}
                  </span>
                }
              </div>
            </div>

            <!-- Upload / Delete Button -->
            <div class="flex items-center gap-2 flex-shrink-0">
              @if (doc.uploaded) {
                <button type="button" 
                  [disabled]="store.apiLoading()"
                  (click)="removeFile(doc.code)"
                  class="border border-rose-200 hover:border-rose-300 text-rose-600 hover:bg-rose-50 dark:hover:bg-rose-950/20 font-bold text-[10px] px-3 py-2 rounded-lg transition-all flex items-center justify-center gap-1.5 cursor-pointer disabled:opacity-50 disabled:cursor-not-allowed">
                  <i class="pi pi-trash text-[10px]"></i>
                  <span>Supprimer</span>
                </button>
              } @else {
                <label class="bg-slate-100 hover:bg-[#09549e] hover:text-white dark:bg-zinc-800 text-onas-text-title font-bold text-[10px] px-4 py-2.5 rounded-lg transition-all flex items-center justify-center gap-1.5 cursor-pointer shadow-sm hover:shadow"
                  [ngClass]="{'opacity-50 cursor-not-allowed pointer-events-none': store.apiLoading()}">
                  <i class="pi pi-plus text-[10px]"></i>
                  <span>{{ 'branchement.pieces.upload_btn' | translate }}</span>
                  <input type="file" 
                    accept=".pdf,.png,.jpg,.jpeg" 
                    class="hidden" 
                    [disabled]="store.apiLoading()"
                    (change)="onFileSelected($event, doc.code)" />
                </label>
              }
            </div>

          </div>
        }
      </div>

    </div>
  `
})
export class StepPiecesJointesComponent implements OnInit {
  protected store = inject(BranchementStore);
  private languageService = inject(LanguageService);
  private messageService = inject(MessageService);

  get documentsList(): PieceJointeMeta[] {
    return (this.store.formData().piecesJointes || []).filter(
      doc => !doc.stage || doc.stage === 'INITIAL'
    );
  }

  constructor() {
    // Automatically re-validate step validity whenever dynamic documents are modified
    effect(() => {
      this.validateStep();
    });
  }

  ngOnInit() {
    this.validateStep();
  }

  getDocLabel(doc: PieceJointeMeta): string {
    const isAr = this.languageService.currentLang() === 'ar';
    return isAr ? (doc.libelleAr || doc.code) : (doc.libelle || doc.code);
  }

  getFileSize(size?: number): string {
    if (!size) return '';
    const kb = size / 1024;
    return kb > 1024 ? `${(kb / 1024).toFixed(1)} Mo` : `${kb.toFixed(0)} Ko`;
  }

  onFileSelected(event: any, code: string) {
    const fileList: FileList = event.target.files;
    if (fileList.length > 0) {
      const file = fileList[0];
      
      // Validate file extension
      const allowedExtensions = ['pdf', 'png', 'jpg', 'jpeg'];
      const extension = file.name.split('.').pop()?.toLowerCase();
      if (!extension || !allowedExtensions.includes(extension)) {
        this.messageService.add({
          severity: 'error',
          summary: 'Fichier non supporté',
          detail: 'Seuls les fichiers PDF, PNG, JPG et JPEG sont autorisés.'
        });
        return;
      }

      // Validate file size (5 MB max)
      const maxSize = 5 * 1024 * 1024;
      if (file.size > maxSize) {
        this.messageService.add({
          severity: 'error',
          summary: 'Fichier trop volumineux',
          detail: 'La taille du fichier ne doit pas dépasser 5 Mo.'
        });
        return;
      }

      this.store.selectLocalFile(code, file);
    }
  }

  removeFile(code: string) {
    this.store.removeLocalFile(code);
  }

  private validateStep() {
    const docs = this.documentsList;
    if (docs.length === 0) {
      this.store.updateStepValidity(1, false);
      return;
    }
    const allRequiredUploaded = docs
      .filter(d => d.required)
      .every(d => d.uploaded);
    
    this.store.updateStepValidity(1, allRequiredUploaded);
  }
}
