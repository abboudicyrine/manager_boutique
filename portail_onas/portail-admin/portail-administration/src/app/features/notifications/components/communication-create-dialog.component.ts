import { Component, Input, Output, EventEmitter, OnInit, OnChanges, SimpleChanges, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { AutoCompleteModule } from 'primeng/autocomplete';
import { InputTextModule } from 'primeng/inputtext';
import { TextareaModule } from 'primeng/textarea';
import { MessageService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { CommunicationService } from '../../../core/services/communication.service';
import { AdminBranchementService } from '../../../core/services/branchement.service';
import { LoaderStore } from '../../../core/ui/loader.store';

@Component({
  selector: 'app-communication-create-dialog',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TranslateModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    DialogModule,
    SelectModule,
    AutoCompleteModule,
    InputTextModule,
    TextareaModule
  ],
  template: `
    <p-dialog 
      [(visible)]="visible" 
      [header]="'communications.new' | translate" 
      [modal]="true" 
      [resizable]="false"
      [draggable]="false"
      (onHide)="onClose()"
      styleClass="w-[95vw] md:w-[90vw] lg:w-[750px] rounded-2xl overflow-hidden border border-onas-border-card shadow-xl"
      contentStyleClass="p-5 bg-onas-bg-card text-onas-text-body max-h-[80vh] overflow-y-auto">
      
      <div class="flex flex-col gap-5">
        
        <!-- SECTION 1: CIBLE (Target) -->
        <div class="flex flex-col gap-2 pb-4 border-b border-onas-border-subtle/50">
          <h3 class="text-xs font-bold text-onas-text-title flex items-center gap-2 mb-1">
            <span class="w-4 h-4 rounded-full bg-onas-primary/10 text-onas-primary flex items-center justify-center text-[10px] font-bold">1</span>
            {{ 'communications.target' | translate }}
          </h3>
          
          <div class="grid grid-cols-1 gap-3">
            
            <!-- Target Type selection (Only if target is not locked) -->
            <div class="flex flex-col gap-1.5" *ngIf="!lockTarget">
              <label class="text-[11px] font-bold text-onas-text-title">{{ 'communications.targetType' | translate }} *</label>
              <p-select 
                [options]="targetTypeOptions"
                optionLabel="label"
                optionValue="value"
                [(ngModel)]="createForm.targetType"
                (onChange)="onTargetTypeChange()"
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selected>
                  <div class="mt-1">{{ selected ? (selected.label | translate) : '' }}</div>
                </ng-template>
                <ng-template pTemplate="item" let-opt>
                  <div [class.opacity-50]="opt.disabled" class="flex items-center justify-between w-full">
                    <span>{{ opt.label | translate }}</span>
                  </div>
                </ng-template>
              </p-select>
            </div>

            <!-- Autocomplete Demands Selector (Only if target is not locked and is Branchement) -->
            <div class="flex flex-col gap-1.5" *ngIf="!lockTarget && createForm.targetType === 'BRANCHEMENT'">
              <label class="text-[11px] font-bold text-onas-text-title">{{ 'communications.targetType.BRANCHEMENT' | translate }} *</label>
              
              <div class="w-full" *ngIf="!selectedBranchementDetail">
                <p-autoComplete 
                  [(ngModel)]="selectedBranchement" 
                  [suggestions]="branchementSuggestions" 
                  (completeMethod)="searchBranchements($event)" 
                  (onSelect)="onBranchementSelect($event)"
                  field="numeroDemande" 
                  [placeholder]="'communications.create.searchPlaceholder' | translate"
                  [style]="{'width':'100%'}"
                  [inputStyle]="{'width':'100%'}"
                  appendTo="body"
                  styleClass="w-full autocomplete-custom"
                >
                  <ng-template let-b pTemplate="item">
                    <div class="flex flex-col gap-0.5 text-xs">
                      <span class="font-black text-onas-text-title">{{ b.numeroDemande }}</span>
                      <span class="text-[10px] text-onas-text-muted font-medium">{{ b.nom }} {{ b.prenom }} ({{ b.demandeur }})</span>
                      <span class="text-[9px] font-bold text-onas-ui-text-accent mt-0.5">{{ b.statut }}</span>
                    </div>
                  </ng-template>
                </p-autoComplete>
              </div>

              <!-- Selection Resume Card -->
              <div 
                *ngIf="selectedBranchementDetail" 
                class="mt-1 p-3 rounded-xl border border-onas-primary/20 bg-onas-primary/5 flex flex-col gap-1.5">
                <div class="flex justify-between items-center pb-1.5 border-b border-onas-primary/10">
                  <span class="font-black text-xs text-onas-primary">{{ selectedBranchementDetail.numeroDemande }}</span>
                  <p-button 
                    [label]="'communications.create.change' | translate"
                    icon="pi pi-pencil"
                    [text]="true"
                    severity="secondary"
                    (onClick)="clearSelectedDemande()"
                    styleClass="text-[10px] font-bold p-0 h-auto">
                  </p-button>
                </div>
                <div class="grid grid-cols-2 gap-x-4 gap-y-1 text-xs">
                  <div>
                    <span class="text-[10px] text-onas-text-muted block">{{ 'communications.citizen' | translate }}</span>
                    <span class="font-bold text-onas-text-title">{{ selectedBranchementDetail.nom }} {{ selectedBranchementDetail.prenom }}</span>
                  </div>
                  <div>
                    <span class="text-[10px] text-onas-text-muted block">{{ 'communications.create.email' | translate }}</span>
                    <span class="font-semibold text-onas-text-body">{{ selectedBranchementDetail.email || selectedBranchementDetail.demandeur }}</span>
                  </div>
                </div>
              </div>
            </div>

            <!-- Display locked target details -->
            <div *ngIf="lockTarget" class="mt-1 p-3 rounded-xl border border-onas-primary/20 bg-onas-primary/5 flex flex-col gap-1.5">
               <div class="flex justify-between items-center pb-1.5 border-b border-onas-primary/10">
                <span class="font-black text-xs text-onas-primary">{{ targetReference }}</span>
                <span class="text-[10px] text-onas-text-muted font-bold">{{ 'communications.create.lockedTarget' | translate }}</span>
              </div>
              <div class="grid grid-cols-2 gap-x-4 gap-y-1 text-xs" *ngIf="selectedBranchementDetail">
                <div>
                  <span class="text-[10px] text-onas-text-muted block">{{ 'communications.citizen' | translate }}</span>
                  <span class="font-bold text-onas-text-title">{{ selectedBranchementDetail.nom }} {{ selectedBranchementDetail.prenom }}</span>
                </div>
                <div>
                  <span class="text-[10px] text-onas-text-muted block">{{ 'communications.create.email' | translate }}</span>
                  <span class="font-semibold text-onas-text-body">{{ selectedBranchementDetail.email || selectedBranchementDetail.demandeur }}</span>
                </div>
              </div>
            </div>

          </div>
        </div>

        <!-- SECTION 2: TYPE DE NOTIFICATION -->
        <div class="flex flex-col gap-2 pb-4 border-b border-onas-border-subtle/50">
          <h3 class="text-xs font-bold text-onas-text-title flex items-center gap-2 mb-1">
            <span class="w-4 h-4 rounded-full bg-onas-primary/10 text-onas-primary flex items-center justify-center text-[10px] font-bold">2</span>
            {{ 'communications.type' | translate }}
          </h3>
          
          <div class="grid grid-cols-1 md:grid-cols-3 gap-3">
            <!-- TEXT Card -->
            <div 
              (click)="selectType('TEXT')"
              [class.border-onas-primary]="createForm.type === 'TEXT'"
              [class.bg-onas-primary/5]="createForm.type === 'TEXT'"
              class="border border-onas-border-card rounded-xl p-3 cursor-pointer hover:border-onas-primary/30 transition-all flex flex-col items-center justify-center text-center gap-1.5 h-[115px]">
              <div class="w-8 h-8 rounded-full bg-onas-ui-hover flex items-center justify-center text-onas-primary shrink-0">
                <i class="pi pi-info-circle text-xs"></i>
              </div>
              <div class="flex flex-col gap-0.5 min-w-0">
                <span class="font-bold text-[11px] text-onas-text-title truncate">{{ 'communications.type.TEXT' | translate }}</span>
                <span class="text-[9px] text-onas-text-muted leading-tight truncate-2-lines">{{ 'communications.infoText' | translate }}</span>
              </div>
            </div>

            <!-- ATTACHMENT Card -->
            <div 
              (click)="selectType('ATTACHMENT')"
              [class.border-onas-primary]="createForm.type === 'ATTACHMENT'"
              [class.bg-onas-primary/5]="createForm.type === 'ATTACHMENT'"
              class="border border-onas-border-card rounded-xl p-3 cursor-pointer hover:border-onas-primary/30 transition-all flex flex-col items-center justify-center text-center gap-1.5 h-[115px]">
              <div class="w-8 h-8 rounded-full bg-onas-ui-hover flex items-center justify-center text-onas-accent shrink-0">
                <i class="pi pi-paperclip text-xs"></i>
              </div>
              <div class="flex flex-col gap-0.5 min-w-0">
                <span class="font-bold text-[11px] text-onas-text-title truncate">{{ 'communications.type.ATTACHMENT' | translate }}</span>
                <span class="text-[9px] text-onas-text-muted leading-tight truncate-2-lines">{{ 'communications.complementText' | translate }}</span>
              </div>
            </div>

            <!-- PAYMENT Card -->
            <div 
              (click)="isPaymentOptionAvailable() && selectType('PAYMENT')"
              [class.border-onas-primary]="createForm.type === 'PAYMENT'"
              [class.bg-onas-primary/5]="createForm.type === 'PAYMENT'"
              [class.opacity-50]="!isPaymentOptionAvailable()"
              [class.cursor-not-allowed]="!isPaymentOptionAvailable()"
              [class.cursor-pointer]="isPaymentOptionAvailable()"
              class="border border-onas-border-card rounded-xl p-3 transition-all flex flex-col items-center justify-center text-center gap-1.5 h-[115px]"
              [pTooltip]="isPaymentOptionAvailable() ? '' : ('communications.create.paymentTooltip' | translate)"
              tooltipPosition="top">
              <div class="w-8 h-8 rounded-full bg-onas-ui-hover flex items-center justify-center text-onas-primary shrink-0" [class.text-onas-text-muted]="!isPaymentOptionAvailable()">
                <i class="pi pi-credit-card text-xs"></i>
              </div>
              <div class="flex flex-col gap-0.5 min-w-0">
                <span class="font-bold text-[11px] text-onas-text-title truncate" [class.text-onas-text-muted]="!isPaymentOptionAvailable()">{{ 'communications.type.PAYMENT' | translate }}</span>
                <span class="text-[9px] text-onas-text-muted leading-tight truncate-2-lines">{{ 'communications.create.paymentDesc' | translate }}</span>
              </div>
            </div>
          </div>

          <!-- Section Devis (Quotes Selector) for PAYMENT Type -->
          <div *ngIf="createForm.type === 'PAYMENT'" class="flex flex-col gap-2 mt-3 pt-3 border-t border-dashed border-onas-border-subtle/50 text-start animate-fadein">
            <label class="text-[11px] font-bold text-onas-text-title">{{ 'communications.create.selectQuote' | translate }}</label>
            
            <div *ngIf="loadingQuotes()" class="flex justify-center items-center py-4">
              <i class="pi pi-spin pi-spinner text-onas-primary"></i>
            </div>
            
            <div *ngIf="!loadingQuotes() && quotes().length === 0" class="text-xs text-rose-500 font-bold p-2 bg-rose-500/10 rounded-xl">
              {{ 'communications.create.noQuotes' | translate }}
            </div>
            
            <div *ngIf="!loadingQuotes() && quotes().length > 0" class="flex flex-col gap-2">
              <div 
                *ngFor="let q of quotes()" 
                [class.border-onas-primary]="createForm.quoteId === q.id"
                [class.bg-onas-primary/5]="createForm.quoteId === q.id"
                [class.opacity-50]="!q.selectable"
                [class.pointer-events-none]="!q.selectable"
                (click)="q.selectable && selectQuote(q)"
                class="border border-onas-border-card rounded-xl p-3.5 cursor-pointer hover:border-onas-primary/30 transition-all flex justify-between items-center text-xs">
                <div class="flex flex-col gap-0.5">
                  <span class="font-bold text-onas-text-title">
                    {{ q.type === 'FULL_WORKS' ? ('communications.create.quoteFullWorks' | translate) : ('communications.create.quoteAssistance' | translate) }}
                  </span>
                  <span class="text-[10px] text-onas-text-muted" *ngIf="q.expiresAt">
                    {{ 'communications.create.expiresAt' | translate }} {{ q.expiresAt | date:'dd/MM/yyyy' }}
                  </span>
                </div>
                <div class="flex items-center gap-3">
                  <span class="font-black text-onas-primary text-sm">{{ q.amount | number:'1.3-3' }} {{ q.currency }}</span>
                  <i class="pi pi-check-circle text-onas-primary text-base" *ngIf="createForm.quoteId === q.id"></i>
                </div>
              </div>
            </div>
          </div>

        </div>

        <!-- SECTION 3: MESSAGE DETAILS -->
        <div class="flex flex-col gap-2">
          <h3 class="text-xs font-bold text-onas-text-title flex items-center gap-2 mb-1">
            <span class="w-4 h-4 rounded-full bg-onas-primary/10 text-onas-primary flex items-center justify-center text-[10px] font-bold">3</span>
            {{ 'communications.message' | translate }}
          </h3>
          
          <div class="flex flex-col gap-3">
            <!-- Sujet -->
            <div class="flex flex-col gap-1.5 text-start">
              <label for="create_subject" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.subject' | translate }} *</label>
              <input 
                id="create_subject"
                pInputText
                type="text"
                [(ngModel)]="createForm.subject"
                [placeholder]="'communications.create.subjectPlaceholder' | translate"
                maxlength="200"
                class="rounded-xl border border-onas-border-card px-4 py-2.5 text-xs font-semibold text-onas-text-body bg-onas-bg-card w-full"
              />
              <small class="text-[9px] text-onas-text-muted text-end block">{{ createForm.subject.length }} / 200</small>
            </div>

            <!-- Message -->
            <div class="flex flex-col gap-1.5 text-start">
              <label for="create_message" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.message' | translate }} *</label>
              <textarea 
                id="create_message"
                pTextarea
                [rows]="5"
                [(ngModel)]="createForm.message"
                [placeholder]="'communications.create.messagePlaceholder' | translate"
                maxlength="2000"
                class="rounded-xl border border-onas-border-card p-4 text-xs font-semibold text-onas-text-body bg-onas-bg-card min-h-[120px] resize-none w-full"
              ></textarea>
              <small class="text-[9px] text-onas-text-muted text-end block">{{ createForm.message.length }} / 2000</small>
            </div>
          </div>
        </div>
      </div>

      <ng-template pTemplate="footer">
        <div class="flex justify-end gap-3 w-full border-t border-onas-border-subtle/30 pt-4 bg-onas-bg-card">
          <p-button 
            [label]="'communications.conversation.cancelButton' | translate" 
            severity="secondary" 
            [text]="true"
            (onClick)="onCancel()"
            styleClass="rounded-xl font-bold text-xs px-6 py-2.5 border border-onas-border-card hover:bg-onas-ui-hover">
          </p-button>
          <p-button 
            [label]="'communications.conversation.send' | translate" 
            severity="primary" 
            [raised]="true"
            [disabled]="!isCreateFormValid()"
            (onClick)="onSubmit()"
            styleClass="rounded-xl font-bold text-xs px-8 py-2.5">
          </p-button>
        </div>
      </ng-template>
    </p-dialog>
  `
})
export class CommunicationCreateDialogComponent implements OnInit, OnChanges {
  private commService = inject(CommunicationService);
  private branchementService = inject(AdminBranchementService);
  private messageService = inject(MessageService);
  private loaderStore = inject(LoaderStore);
  private destroyRef = inject(DestroyRef);
  private translateService = inject(TranslateService);

  @Input() visible = false;
  @Input() targetType: 'BRANCHEMENT' | 'CONTRACT' | 'RECLAMATION' | 'IDENTITY' = 'BRANCHEMENT';
  @Input() targetId: string | null = null;
  @Input() targetReference: string | null = null;
  @Input() citizenLogin: string | null = null;
  @Input() lockTarget = false;

  @Output() visibleChange = new EventEmitter<boolean>();
  @Output() created = new EventEmitter<any>();
  @Output() cancelled = new EventEmitter<void>();

  createForm = {
    type: 'TEXT',
    targetType: 'BRANCHEMENT',
    targetId: '',
    targetReference: '',
    citizenLogin: '',
    subject: '',
    message: '',
    quoteId: ''
  };

  selectedBranchement: any = null;
  selectedBranchementDetail: any = null;
  branchementSuggestions: any[] = [];

  // Payment devis options list
  quotes = signal<any[]>([]);
  loadingQuotes = signal<boolean>(false);

  // Hardcoded for demo/extension checks
  targetTypeOptions = [
    { label: 'communications.targetType.BRANCHEMENT', value: 'BRANCHEMENT', disabled: false },
    { label: 'communications.targetType.CONTRACT', value: 'CONTRACT', disabled: true },
    { label: 'communications.targetType.RECLAMATION', value: 'RECLAMATION', disabled: true },
    { label: 'communications.targetType.IDENTITY', value: 'IDENTITY', disabled: true }
  ];

  ngOnInit() {
    this.resetForm();
  }

  ngOnChanges(changes: SimpleChanges) {
    if (changes['visible'] && this.visible) {
      this.resetForm();
      if (this.lockTarget && this.targetId) {
        this.createForm.targetId = this.targetId;
        this.createForm.targetType = this.targetType;
        this.createForm.targetReference = this.targetReference || '';
        this.createForm.citizenLogin = this.citizenLogin || '';
        
        if (this.targetType === 'BRANCHEMENT') {
          this.loadBranchementDetail(this.targetId);
        }
      }
    }
  }

  resetForm() {
    this.createForm = {
      type: 'TEXT',
      targetType: this.targetType || 'BRANCHEMENT',
      targetId: this.targetId || '',
      targetReference: this.targetReference || '',
      citizenLogin: this.citizenLogin || '',
      subject: '',
      message: '',
      quoteId: ''
    };
    this.selectedBranchement = null;
    this.selectedBranchementDetail = null;
    this.branchementSuggestions = [];
    this.quotes.set([]);
  }

  onTargetTypeChange() {
    this.clearSelectedDemande();
    this.selectType('TEXT');
  }

  selectType(type: string) {
    this.createForm.type = type;
    this.createForm.quoteId = '';
    
    if (type === 'PAYMENT' && this.createForm.targetId) {
      this.fetchQuotesForDemand(this.createForm.targetId);
    }
  }

  isPaymentOptionAvailable(): boolean {
    return this.createForm.targetType === 'BRANCHEMENT' && !!this.createForm.targetId;
  }

  fetchQuotesForDemand(demandeId: string) {
    this.loadingQuotes.set(true);
    this.quotes.set([]);
    
    this.commService.getQuotes(demandeId)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loadingQuotes.set(false))
      )
      .subscribe({
        next: (res) => {
          if (res && res.quotes) {
            this.quotes.set(res.quotes);
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: this.translateService.instant('communications.errors.loadQuotes') || 'Impossible de charger les devis pour cette demande.'
          });
        }
      });
  }

  selectQuote(quote: any) {
    this.createForm.quoteId = quote.id;
  }

  searchBranchements(event: any) {
    const query = event.query;
    if (!query || query.trim().length < 2) return;

    this.branchementService.search({ NumeroDemande: query.trim() })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.branchementSuggestions = res.items || [];
        }
      });
  }

  onBranchementSelect(event: any) {
    const selected = event.value || event;
    if (selected && selected.id) {
      this.loadBranchementDetail(selected.id);
    }
  }

  loadBranchementDetail(id: string) {
    this.loaderStore.start();
    this.branchementService.getById(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loaderStore.stop())
      )
      .subscribe({
        next: (detail) => {
          this.selectedBranchementDetail = detail;
          this.createForm.targetId = detail.id;
          this.createForm.targetReference = detail.numeroDemande || '';
          this.createForm.citizenLogin = detail.demandeur || '';
          this.branchementSuggestions = [];
          
          if (this.createForm.type === 'PAYMENT') {
            this.fetchQuotesForDemand(detail.id);
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: this.translateService.instant('communications.errors.loadDetails') || 'Impossible de charger les détails du dossier.'
          });
        }
      });
  }

  clearSelectedDemande() {
    this.selectedBranchement = null;
    this.selectedBranchementDetail = null;
    this.createForm.targetId = '';
    this.createForm.targetReference = '';
    this.createForm.citizenLogin = '';
    this.createForm.quoteId = '';
    this.branchementSuggestions = [];
    this.quotes.set([]);
  }

  isCreateFormValid(): boolean {
    const isBaseValid = !!(
      this.createForm.targetId &&
      this.createForm.type &&
      this.createForm.subject.trim() &&
      this.createForm.message.trim()
    );

    if (this.createForm.type === 'PAYMENT') {
      return isBaseValid && !!this.createForm.quoteId;
    }

    return isBaseValid;
  }

  onSubmit() {
    if (!this.isCreateFormValid()) return;

    this.loaderStore.start();
    
    const payload: any = {
      type: this.createForm.type,
      targetType: this.createForm.targetType,
      targetId: this.createForm.targetId,
      targetReference: this.createForm.targetReference,
      subject: this.createForm.subject.trim(),
      message: this.createForm.message.trim()
    };

    if (this.createForm.type === 'PAYMENT') {
      payload.quoteId = this.createForm.quoteId;
    }

    this.commService.create(payload)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loaderStore.stop())
      )
      .subscribe({
        next: (res) => {
          this.visible = false;
          this.visibleChange.emit(false);
          this.created.emit(res);
          this.resetForm();
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: err?.error?.message || this.translateService.instant('communications.errors.create') || 'Impossible d\'envoyer la notification.'
          });
        }
      });
  }

  onCancel() {
    this.visible = false;
    this.visibleChange.emit(false);
    this.cancelled.emit();
    this.resetForm();
  }

  onClose() {
    this.visibleChange.emit(false);
    this.cancelled.emit();
  }
}
