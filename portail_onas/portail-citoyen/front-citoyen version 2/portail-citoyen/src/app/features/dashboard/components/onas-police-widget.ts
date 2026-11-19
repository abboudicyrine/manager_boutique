import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { PolicesStore } from '../../polices/store/polices.store';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { SkeletonModule } from 'primeng/skeleton';
import { DialogModule } from 'primeng/dialog';
import { RadioButtonModule } from 'primeng/radiobutton';
import { InputTextModule } from 'primeng/inputtext';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ConfirmationService, MessageService } from 'primeng/api';
import { HistoRoleClient } from '../../../core/models/histo-role-client.model';

@Component({
  selector: 'app-onas-police-widget',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    TableModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    SkeletonModule,
    DialogModule,
    RadioButtonModule,
    InputTextModule,
    FormsModule,
    ReactiveFormsModule
  ],
  template: `
    <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden flex flex-col h-full onas-dashboard-widget">
      <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex justify-between items-center min-h-[92px] text-start">
        <div class="flex flex-col">
          <h3 class="text-lg font-black text-onas-text-title tracking-tight uppercase leading-none">{{ 'police.tlt-tab' | translate }}</h3>
          <p class="text-[10px] text-onas-text-muted font-bold uppercase tracking-widest mt-2">{{ 'police.subtitle' | translate }}</p>
        </div>
        <p-button 
          icon="pi pi-plus" 
          [label]="'police.modal-add-tlt-ref' | translate" 
          size="small" 
          severity="primary" 
          (click)="showAddDialog()"
          [raised]="true"
          styleClass="rounded-xl font-black text-[9px]  tracking-widest px-4 h-9 shadow-lg shadow-onas-primary/20 active:scale-95 transition-all ms-2">
        </p-button>
      </div>

      <div class="flex-grow overflow-auto min-h-[400px]">
        @if (store.loading() && !store.hasPolices()) {
          <div class="p-6 flex flex-col gap-4">
            <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
            <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
            <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
          </div>
        } @else {
          <p-table 
            [value]="store.polices()" 
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            styleClass="p-datatable-sm p-datatable-striped border-0">
              <ng-template pTemplate="header">
                <tr class="border-b border-onas-border-card/50">
                  <th class="py-5 px-6 text-start">{{ 'police.col-contrat' | translate }}</th>
                  <th class="py-5 px-6 text-start">{{ 'police.col-prop' | translate }}</th>
                  <th class="py-5 px-6 text-start">{{ 'police.col-adresse' | translate }}</th>
                  <th class="text-center py-5 px-6" style="width: 140px">{{ 'police.col-actions' | translate }}</th>
                </tr>
              </ng-template>
            <ng-template pTemplate="body" let-police>
              <tr class="hover:bg-onas-ui-hover/10 transition-colors border-b border-onas-border-card/30 last:border-0">
                <td class="text-sm font-black text-onas-text-title py-4 px-6 text-start">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'police.col-contrat' | translate }}</span>
                  <div class="flex items-center gap-3">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover flex items-center justify-center shrink-0">
                        <i class="pi pi-file-edit text-onas-ui-text-accent text-xs"></i>
                    </div>
                    <span class="truncate">{{ police.contrat }}</span>
                  </div>
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6 text-start">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'police.col-prop' | translate }}</span>
                  {{ police.nameProp }}
                </td>
                <td class="text-sm text-onas-text-muted py-4 px-6 max-w-[200px] text-start">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'police.col-adresse' | translate }}</span>
                  <span class="block truncate" [pTooltip]="police.adressPdl">{{ police.adressPdl }}</span>
                </td>
                <td class="text-center py-4 px-6">
                  <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'police.col-actions' | translate }}</span>
                  <div class="flex justify-center gap-2">
                    <p-button 
                      icon="pi pi-history" 
                      size="small" 
                      [text]="true" 
                      severity="secondary" 
                      (click)="goToHistory(police.idContrat)"
                      [pTooltip]="'police.btn-histo' | translate"
                      tooltipPosition="bottom" 
                      styleClass="rounded-xl w-10 h-10 rtl:rotate-180">
                    </p-button>
                    <p-button 
                      icon="pi pi-trash" 
                      size="small" 
                      [text]="true" 
                      severity="danger" 
                      (click)="confirmDelete(police)"
                      [pTooltip]="'police.btn-delete' | translate"
                      tooltipPosition="bottom"
                      styleClass="rounded-xl w-10 h-10">
                    </p-button>
                  </div>
                </td>
              </tr>
            </ng-template>
            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="4" class="text-center p-16">
                  <div class="flex flex-col items-center gap-4">
                    <div class="w-20 h-20 bg-onas-bg-soft rounded-full flex items-center justify-center shadow-inner">
                      <i class="pi pi-inbox text-onas-text-muted/30 text-4xl"></i>
                    </div>
                    <span class="text-onas-text-muted font-bold italic tracking-tight">{{ 'lbl_no_data' | translate }}</span>
                  </div>
                </td>
              </tr>
            </ng-template>
          </p-table>
        }
      </div>

      <div class="p-5 bg-onas-bg-soft/50 border-t border-onas-border-card text-[9px] text-onas-text-muted uppercase tracking-[0.2em] font-black text-center flex justify-center gap-3 items-center">
        <i class="pi pi-database text-[8px] text-onas-primary animate-pulse"></i>
        <span>{{ 'lbl_total' | translate }}: {{ store.polices().length }} {{ 'police.unit-label' | translate }}</span>
      </div>
    </div>

    <!-- Add Contract Dialog -->
    <p-dialog 
        [(visible)]="displayAddDialog" 
        [header]="'police.modal-add-tlt-ref' | translate" 
        [modal]="true" 
        [draggable]="false" 
        [resizable]="false"
        appendTo="body"
        styleClass="w-full max-w-[450px] rounded-2xl overflow-hidden shadow-2xl">
        
        <form [formGroup]="addForm" (ngSubmit)="onAddSubmit()" class="flex flex-col gap-6 mt-4">
            <div class="flex flex-col gap-4">
                <div class="flex flex-col gap-3 bg-onas-bg-soft p-4 rounded-2xl border border-onas-border-card text-start">
                   <div class="flex items-center gap-3">
                        <p-radioButton name="typeReference" value="0" formControlName="typeReference" inputId="sonede-w"></p-radioButton>
                        <label for="sonede-w" class="text-sm font-bold text-onas-text-title cursor-pointer">{{ 'police.trt-refe-sonede' | translate }}</label>
                    </div>
                    <div class="flex items-center gap-3">
                        <p-radioButton name="typeReference" value="1" formControlName="typeReference" inputId="onas-w"></p-radioButton>
                        <label for="onas-w" class="text-sm font-bold text-onas-text-title cursor-pointer">{{ 'police.trt-refe-onas' | translate }}</label>
                    </div>
                </div>

                <div class="flex flex-col gap-2 text-start">
                    <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'police.modal-add-input' | translate }}</label>
                    <input pInputText formControlName="contrat" class="w-full rounded-xl border-onas-border-card focus:ring-onas-primary/20 py-3" [placeholder]="'Ex: 12345678'" />
                    @if (addForm.get('contrat')?.invalid && addForm.get('contrat')?.touched) {
                        <small class="text-red-500 ms-1 font-medium italic text-[10px]">{{ 'error.msg-err-champs-obl' | translate }}</small>
                    }
                </div>
            </div>

            <div class="flex justify-end gap-3 mt-4 pt-6 border-t border-onas-border-card">
                <p-button 
                    [label]="'btn_annuler' | translate" 
                    severity="secondary" 
                    [text]="true" 
                    (click)="displayAddDialog = false"
                    styleClass="rounded-xl px-8 font-black uppercase text-[10px] tracking-widest">
                </p-button>
                <p-button 
                    type="submit"
                    [label]="'btn_valider' | translate" 
                    [disabled]="addForm.invalid || store.loading()"
                    [loading]="store.loading()"
                    severity="primary"
                    styleClass="rounded-xl px-12 shadow-lg shadow-onas-primary/20 font-black uppercase text-[10px] tracking-[0.2em] active:scale-95 transition-all">
                </p-button>
            </div>
        </form>
    </p-dialog>
  `
})
export class OnasPoliceWidget implements OnInit {
  protected store = inject(PolicesStore);
  private router = inject(Router);
  private fb = inject(FormBuilder);
  private confirmationService = inject(ConfirmationService);
  private messageService = inject(MessageService);
  private translate = inject(TranslateService);

  ngOnInit() {
    this.store.loadPolices();
  }

  displayAddDialog = false;
  addForm: FormGroup = this.fb.group({
    typeReference: ['1', Validators.required],
    contrat: ['', Validators.required]
  });

  showAddDialog() {
    this.addForm.reset({ typeReference: '0', contrat: '' });
    this.displayAddDialog = true;
  }

  onAddSubmit() {
    if (this.addForm.valid) {
      this.store.addContract(this.addForm.value, (data: any) => {
        if (data && data.except) {
          this.messageService.add({
            severity: 'warn',
            summary: 'Attention',
            detail: data.except
          });
        } else {
          this.messageService.add({
            severity: 'success',
            summary: this.translate.instant('lbl_success'),
            detail: this.translate.instant('succes.msg-suc-add-cont')
          });
        }
      });
      this.displayAddDialog = false;
    }
  }

  confirmDelete(police: HistoRoleClient) {
    this.confirmationService.confirm({
      message: this.translate.instant('police.modal-delete-msg'),
      header: this.translate.instant('police.modal-delete-tlt'),
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: this.translate.instant('btn_valider'),
      rejectLabel: this.translate.instant('btn_annuler'),
      rejectButtonStyleClass: 'p-button-text p-button-secondary',
      accept: () => {
        this.store.removeContract(police, (data: any) => {
          this.messageService.add({
            severity: 'success',
            summary: this.translate.instant('lbl_success'),
            detail: this.translate.instant('succes.msg-suc-del-cont')
          });
        });
      }
    });
  }

  goToHistory(idContrat?: string) {
    if (idContrat) {
      this.router.navigate(['/polices', idContrat, 'history']);
    }
  }
}
