import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule, Router } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { InputTextModule } from 'primeng/inputtext';
import { RadioButtonModule } from 'primeng/radiobutton';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { ConfirmationService, MessageService } from 'primeng/api';
import { PolicesStore } from './store/polices.store';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { HistoRoleClient } from '../../core/models/histo-role-client.model';

@Component({
    selector: 'app-polices',
    standalone: true,
    imports: [
        CommonModule,
        RouterModule,
        TranslateModule,
        TableModule,
        ButtonModule,
        TooltipModule,
        DialogModule,
        InputTextModule,
        RadioButtonModule,
        FormsModule,
        ReactiveFormsModule,
        PageHeaderComponent,
        EmptyStateComponent
    ],
    template: `
        <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
            <app-page-header 
                [title]="'menu.polices' | translate" 
                [subtitle]="'police.subtitle' | translate">
                <div actions>
                    <p-button 
                        [label]="'police.modal-add-tlt-ref' | translate" 
                        icon="pi pi-plus" 
                        (click)="showAddDialog()"
                        severity="primary" 
                        [raised]="true"
                        styleClass="rounded-xl font-bold px-6">
                    </p-button>
                </div>
            </app-page-header>

            <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg">
                <p-table 
                    [value]="store.polices()" 
                    [responsiveLayout]="'stack'" 
                    [breakpoint]="'960px'"
                    styleClass="p-datatable-lg p-datatable-striped border-0">
                    <ng-template pTemplate="header">
                        <tr class="border-b border-onas-border-subtle/50">
                            <th class="py-6 px-8">{{ 'police.col-contrat' | translate }}</th>
                            <th class="py-6 px-8">{{ 'police.col-prop' | translate }}</th>
                            <th class="py-6 px-8">{{ 'police.col-adresse' | translate }}</th>
                            <th class="text-center py-6 px-8" style="width: 180px">{{ 'police.col-actions' | translate }}</th>
                        </tr>
                    </ng-template>
                    <ng-template pTemplate="body" let-police>
                        <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                            <td class="text-base font-black text-onas-text-title py-5 px-8">
                                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'police.col-contrat' | translate }}</span>
                                <div class="flex items-center gap-4">
                                    <div class="w-10 h-10 rounded-xl bg-onas-ui-hover flex items-center justify-center">
                                        <i class="pi pi-file-edit text-onas-ui-text-accent text-sm"></i>
                                    </div>
                                    {{ police.contrat }}
                                </div>
                            </td>
                            <td class="text-sm text-onas-text-body py-5 px-8">
                                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'police.col-prop' | translate }}</span>
                                {{ police.nameProp }}
                            </td>
                            <td class="text-sm text-onas-text-muted py-5 px-8 max-w-[300px] truncate">
                                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'police.col-adresse' | translate }}</span>
                                {{ police.adressPdl }}
                            </td>
                            <td class="text-center py-5 px-8">
                                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'police.col-actions' | translate }}</span>
                                <div class="flex justify-center gap-3">
                                    <p-button 
                                        icon="pi pi-history" 
                                        [text]="true" 
                                        severity="secondary" 
                                        (click)="goToHistory(police.idContrat)"
                                        [pTooltip]="'police.btn-histo' | translate" 
                                        styleClass="rounded-xl w-12 h-12">
                                    </p-button>
                                    <p-button 
                                        icon="pi pi-trash" 
                                        [text]="true" 
                                        severity="danger" 
                                        (click)="confirmDelete(police)"
                                        [pTooltip]="'police.btn-delete' | translate" 
                                        styleClass="rounded-xl w-12 h-12">
                                    </p-button>
                                </div>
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
        </div>

        <!-- Add Contract Dialog -->
        <p-dialog 
            [(visible)]="displayAddDialog" 
            [header]="'police.modal-add-tlt-ref' | translate" 
            [modal]="true" 
            [draggable]="false" 
            [resizable]="false"
            styleClass="w-full max-w-[500px] rounded-2xl overflow-hidden shadow-2xl">
            
            <form [formGroup]="addForm" (ngSubmit)="onAddSubmit()" class="flex flex-col gap-6 mt-4">
                <div class="flex flex-col gap-4">
                    <div class="flex items-center gap-4 bg-onas-bg-soft p-4 rounded-2xl border border-onas-border-card">
                        <div class="flex items-center gap-2">
                            <p-radioButton name="typeReference" value="0" formControlName="typeReference" inputId="sonede"></p-radioButton>
                            <label for="sonede" class="text-sm font-bold text-onas-text-body cursor-pointer">{{ 'police.trt-refe-sonede' | translate }}</label>
                        </div>
                        <div class="flex items-center gap-2">
                            <p-radioButton name="typeReference" value="1" formControlName="typeReference" inputId="onas"></p-radioButton>
                            <label for="onas" class="text-sm font-bold text-onas-text-body cursor-pointer">{{ 'police.trt-refe-onas' | translate }}</label>
                        </div>
                    </div>

                    <div class="flex flex-col gap-2">
                        <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ml-1">{{ 'police.modal-add-input' | translate }}</label>
                        <input pInputText formControlName="contrat" class="w-full rounded-xl border-onas-border-card focus:ring-onas-primary/20 py-4" [placeholder]="'Ex: 12345678'" />
                        @if (addForm.get('contrat')?.invalid && addForm.get('contrat')?.touched) {
                            <small class="text-red-500 ml-1 font-medium">{{ 'error.msg-err-champs-obl' | translate }}</small>
                        }
                    </div>
                </div>

                <div class="flex justify-end gap-3 mt-4 pt-6 border-t border-onas-border-subtle">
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
                        styleClass="rounded-xl px-12 shadow-lg shadow-onas-primary/20 font-black uppercase text-[10px] tracking-[0.2em]">
                    </p-button>
                </div>
            </form>
        </p-dialog>
    `
})
export class PolicesComponent implements OnInit {
    protected store = inject(PolicesStore);
    private router = inject(Router);
    private fb = inject(FormBuilder);
    private confirmationService = inject(ConfirmationService);
    private messageService = inject(MessageService);
    private translate = inject(TranslateService);

    displayAddDialog = false;
    addForm: FormGroup = this.fb.group({
        typeReference: ['1', Validators.required],
        contrat: ['', Validators.required]
    });

    ngOnInit() {
        this.store.loadPolices();
    }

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
