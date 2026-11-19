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
import { ReclamationService } from '../services/reclamation.service';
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
    <div class="bg-white dark:bg-zinc-900 shadow-sm rounded-2xl border border-slate-200 dark:border-zinc-800 overflow-hidden h-full transition-all hover:shadow-lg flex flex-col">
      <div class="p-6 border-b border-slate-100 dark:border-zinc-800 bg-slate-50/30 dark:bg-zinc-800/20">
        <h3 class="text-lg font-black text-slate-800 dark:text-white tracking-tight">{{ 'reclamation.crd-tlt-rec' | translate }}</h3>
        <p class="text-xs text-slate-500 dark:text-zinc-500 font-medium italic">{{ 'reclamation.subtitle' | translate }}</p>
      </div>

      <div class="p-6 flex-grow">
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="flex flex-col gap-6">
          <p-fluid class="grid grid-cols-1 md:grid-cols-2 gap-6">
            
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">{{ 'reclamation.lbl-input-name' | translate }}</label>
              <p-iconfield>
                <p-inputicon class="pi pi-user text-xs"></p-inputicon>
                <input pInputText formControlName="nomPrenom" class="w-full rounded-xl border-slate-200 dark:border-zinc-800 focus:ring-blue-500/20 py-3" />
              </p-iconfield>
              @if (isInvalid('nomPrenom')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">{{ 'reclamation.lbl-input-rec' | translate }}</label>
              <p-select 
                [options]="types()" 
                formControlName="idTypPrt" 
                optionLabel="libTypPrt" 
                optionValue="idBase"
                [placeholder]="'reclamation.placeholder-subject' | translate"
                class="w-full rounded-xl border-slate-200 dark:border-zinc-800  flex items-center">
              </p-select>
              @if (isInvalid('idTypPrt')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">{{ 'reclamation.lbl-input-ville' | translate }}</label>
              <p-select 
                [options]="cities()" 
                formControlName="ville" 
                optionLabel="name" 
                optionValue="value"
                [filter]="true"
                [placeholder]="'reclamation.placeholder-city' | translate"
                class="w-full rounded-xl border-slate-200 dark:border-zinc-800 flex items-center">
              </p-select>
              @if (isInvalid('ville')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">{{ 'reclamation.lbl-input-mob' | translate }}</label>
              <p-iconfield>
                <p-inputicon class="pi pi-mobile text-xs"></p-inputicon>
                <input pInputText formControlName="telMobile" class="w-full rounded-xl border-slate-200 dark:border-zinc-800 focus:ring-blue-500/20 py-3" />
              </p-iconfield>
              @if (isInvalid('telMobile')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ (form.get('telMobile')?.errors?.['required'] ? 'error.msg-err-champs-obl' : 'err_phone_input') | translate }}
                </p-message>
              }
            </div>

            <div class="col-span-1 md:col-span-2 flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">{{ 'reclamation.lbl-input-lieu' | translate }}</label>
              <p-iconfield>
                <p-inputicon class="pi pi-map-marker text-xs"></p-inputicon>
                <input pInputText formControlName="lieuReclamation" class="w-full rounded-xl border-slate-200 dark:border-zinc-800 focus:ring-blue-500/20 py-3" />
              </p-iconfield>
              @if (isInvalid('lieuReclamation')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">{{ 'error.msg-err-champs-obl' | translate }}</p-message>
              }
            </div>

            <div class="col-span-1 md:col-span-2 flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">{{ 'reclamation.lbl-input-com' | translate }}</label>
              <textarea pTextarea formControlName="commentaire" rows="3" class="w-full rounded-xl border-slate-200 dark:border-zinc-800 focus:ring-blue-500/20 resize-none py-3"></textarea>
            </div>

          </p-fluid>

          <div class="flex justify-end gap-3 mt-4 border-t border-slate-100 dark:border-zinc-800 pt-8">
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
              styleClass="rounded-xl px-12 shadow-lg shadow-blue-500/20 font-black  text-[10px] tracking-[0.2em] active:scale-95 transition-all">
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
