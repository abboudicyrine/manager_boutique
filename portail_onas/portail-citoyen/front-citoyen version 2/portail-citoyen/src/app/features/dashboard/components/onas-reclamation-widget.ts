import { Component, inject, OnInit, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, FormGroup, Validators } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { TextareaModule } from 'primeng/textarea';
import { MessageModule } from 'primeng/message';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { FluidModule } from 'primeng/fluid';
import { ReclamationService } from '../../reclamations/services/reclamation.service';
import { TypePrestation } from '../../../core/models/type-prestation.model';
import { LIST_ARRONDISSEMENT } from '../../../core/utils/list-arrondissement';
import { MessageService } from 'primeng/api';
import { DashboardRefreshService } from '../../../core/services/dashboard-refresh.service';

@Component({
  selector: 'app-onas-reclamation-widget',
  standalone: true,
  imports: [
    CommonModule, 
    FormsModule, 
    ReactiveFormsModule, 
    TranslateModule, 
    InputTextModule, 
    ButtonModule, 
    SelectModule, 
    TextareaModule, 
    MessageModule,
    IconFieldModule,
    InputIconModule,
    FluidModule
  ],
  template: `
    <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden h-full onas-dashboard-widget flex flex-col">
      <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex flex-col justify-center min-h-[92px] text-start">
        <h3 class="text-lg font-black text-onas-text-title tracking-tight uppercase leading-none">{{ 'reclamation.crd-tlt-rec' | translate }}</h3>
        <p class="text-[10px] text-onas-text-muted font-bold uppercase tracking-widest mt-2">{{ 'reclamation.subtitle' | translate }}</p>
      </div>

      <div class="p-6 flex-grow">
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-6">
          <p-fluid class="grid grid-cols-1 md:grid-cols-2 gap-x-6 gap-y-5">
            
            <div class="flex flex-col gap-2 text-start">
              <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'reclamation.lbl-input-name' | translate }}</label>
              <p-iconfield>
                <p-inputicon class="pi pi-user text-xs"></p-inputicon>
                <input pInputText formControlName="nomPrenom" class="w-full rounded-xl border-onas-border-card focus:ring-onas-primary/20 py-3 text-sm" />
              </p-iconfield>
              @if (isInvalid('nomPrenom')) {
                <p-message severity="error" variant="simple" size="small" class="ms-1 text-[10px]">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="flex flex-col gap-2 text-start">
              <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'reclamation.lbl-input-rec' | translate }}</label>
              <p-select 
                [options]="types()" 
                formControlName="idTypPrt" 
                optionLabel="libTypPrt" 
                optionValue="idBase"
                [placeholder]="'reclamation.placeholder-subject' | translate"
                appendTo="body"
                class="w-full rounded-xl border-onas-border-card flex items-center text-sm">
              </p-select>
              @if (isInvalid('idTypPrt')) {
                <p-message severity="error" variant="simple" size="small" class="ms-1 text-[10px]">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="flex flex-col gap-2 text-start">
              <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'reclamation.lbl-input-ville' | translate }}</label>
              <p-select 
                [options]="cities()" 
                formControlName="ville" 
                optionLabel="name" 
                optionValue="value"
                [filter]="true"
                [placeholder]="'reclamation.placeholder-city' | translate"
                appendTo="body"
                class="w-full rounded-xl border-onas-border-card flex items-center text-sm">
              </p-select>
              @if (isInvalid('ville')) {
                <p-message severity="error" variant="simple" size="small" class="ms-1 text-[10px]">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="flex flex-col gap-2 text-start">
              <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'reclamation.lbl-input-mob' | translate }}</label>
              <p-iconfield>
                <p-inputicon class="pi pi-mobile text-xs"></p-inputicon>
                <input pInputText formControlName="telMobile" class="w-full rounded-xl border-onas-border-card focus:ring-onas-primary/20 py-3 text-sm" />
              </p-iconfield>
              @if (isInvalid('telMobile')) {
                <p-message severity="error" variant="simple" size="small" class="ms-1 text-[10px]">
                  {{ (form.get('telMobile')?.errors?.['required'] ? 'error.msg-err-champs-obl' : 'err_email_input') | translate }}
                </p-message>
              }
            </div>

            <div class="col-span-1 md:col-span-2 flex flex-col gap-2 text-start">
              <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'reclamation.lbl-input-lieu' | translate }}</label>
              <p-iconfield>
                <p-inputicon class="pi pi-map-marker text-xs"></p-inputicon>
                <input pInputText formControlName="lieuReclamation" class="w-full rounded-xl border-onas-border-card focus:ring-onas-primary/20 py-3 text-sm" />
              </p-iconfield>
              @if (isInvalid('lieuReclamation')) {
                <p-message severity="error" variant="simple" size="small" class="ms-1 text-[10px]">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="col-span-1 md:col-span-2 flex flex-col gap-2 text-start">
              <label class="text-[10px] font-black text-onas-text-muted uppercase tracking-widest ms-1">{{ 'reclamation.lbl-input-com' | translate }}</label>
              <textarea pTextarea formControlName="commentaire" rows="3" class="w-full rounded-xl border-onas-border-card focus:ring-onas-primary/20 resize-none py-3 text-sm"></textarea>
            </div>

          </p-fluid>

          <div class="flex justify-end gap-3 mt-4 border-t border-onas-border-card pt-8">
            <p-button 
              [label]="'btn_annuler' | translate" 
              severity="secondary" 
              [text]="true" 
              (click)="onReset()"
              [disabled]="loading()"
              styleClass="rounded-xl px-8 font-black  text-[10px] tracking-widest">
            </p-button>
            <p-button 
              type="submit"
              [label]="'btn_valider' | translate" 
              [disabled]="form.invalid || loading()"
              [loading]="loading()"
              severity="primary"
              styleClass="rounded-xl px-12 shadow-lg shadow-onas-primary/20 font-black  text-[10px] tracking-[0.2em] active:scale-95 transition-all">
            </p-button>
          </div>
        </form>
      </div>
    </div>
  `
})
export class OnasReclamationWidget implements OnInit {
  private fb = inject(FormBuilder);
  private reclamationService = inject(ReclamationService);
  private translate = inject(TranslateService);
  private messageService = inject(MessageService);
  private refreshService = inject(DashboardRefreshService);
  
  protected cities = computed(() => {
    const lang = this.translate.currentLang || 'fr';
    return (LIST_ARRONDISSEMENT as any)[lang] || LIST_ARRONDISSEMENT.fr;
  });

  protected types = signal<TypePrestation[]>([]);
  protected loading = signal<boolean>(false);

  form: FormGroup = this.fb.group({
    nomPrenom: ['', Validators.required],
    idTypPrt: [null, Validators.required],
    ville: [null, Validators.required],
    telMobile: ['', [Validators.required, Validators.pattern(/^[0-9]+$/)]],
    lieuReclamation: ['', Validators.required],
    commentaire: ['']
  });

  ngOnInit() {
    this.reclamationService.listAllTypes().subscribe(data => {
      this.types.set(data);
    });
  }

  isInvalid(controlName: string): boolean {
    const control = this.form.get(controlName);
    return !!(control && control.invalid && (control.dirty || control.touched));
  }

  onReset() {
    this.form.reset();
  }

  onSubmit() {
    if (this.form.valid) {
      this.loading.set(true);
      this.reclamationService.create(this.form.value).subscribe({
        next: () => {
          this.form.reset();
          this.loading.set(false);
          const successLbl = this.translate.instant('lbl_success');
          const msg = this.translate.instant('succes.msg-suc-envoi-rec');
          this.messageService.add({ severity: 'success', summary: successLbl, detail: msg });
          this.refreshService.triggerRefresh();
        },
        error: () => {
          this.loading.set(false);
          const errorLbl = this.translate.instant('lbl_error');
          const msg = this.translate.instant('error.msg-err-creation-rec');
          this.messageService.add({ severity: 'error', summary: errorLbl, detail: msg });
        }
      });
    } else {
      Object.keys(this.form.controls).forEach(key => {
        const control = this.form.get(key);
        control?.markAsTouched();
      });
    }
  }
}
