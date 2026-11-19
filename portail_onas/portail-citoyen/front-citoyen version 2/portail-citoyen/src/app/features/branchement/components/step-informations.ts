import { Component, inject, OnInit, effect, ChangeDetectorRef, untracked, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { of } from 'rxjs';
import { debounceTime, distinctUntilChanged, switchMap, catchError } from 'rxjs/operators';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ConfirmationService } from 'primeng/api';
import { InputTextModule } from 'primeng/inputtext';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MessageModule } from 'primeng/message';
import { FluidModule } from 'primeng/fluid';
import { ButtonModule } from 'primeng/button';
import { TooltipModule } from 'primeng/tooltip';
import { NatureDemande, OptionSonede, CategorieBranchement, ExecutionTravaux } from '../models/branchement.models';
import { BranchementStore } from '../store/branchement.store';
import { BranchementService } from '../services/branchement.service';
import {
  isLotissement,
  requiresSonedeReference,
} from '../rules/branchements.rules';

@Component({
  selector: 'app-step-informations',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    TranslateModule,
    InputTextModule,
    IconFieldModule,
    InputIconModule,
    MessageModule,
    FluidModule,
    ButtonModule,
    TooltipModule
  ],
  template: `
    <div class="flex flex-col gap-8 w-full max-w-3xl mx-auto" [formGroup]="form">
      
      <!-- SECTION 1: Nature de la demande -->
      <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 flex flex-col gap-6">
        <div class="flex items-center gap-3 pb-3 border-b border-slate-100 dark:border-zinc-800">
          <div class="w-8 h-8 rounded-lg bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center font-bold text-sm">
            1
          </div>
          <h3 class="text-sm font-black text-onas-text-title uppercase tracking-wider">
            {{ 'branchement.nature.label' | translate }}
          </h3>
        </div>

        <!-- Nature Choice Cards (Radio buttons) -->
        <div class="flex flex-col md:flex-row justify-center items-stretch gap-6 md:gap-8 w-full">
          @for (option of natureOptions; track option.value) {
            <label 
              class="flex flex-col items-center gap-3 p-5 rounded-xl border cursor-pointer transition-all hover:shadow-md hover:border-[#09549e]/50 w-full md:w-[240px]"
              [ngClass]="{
                'border-[#09549e] dark:border-[#226a7b] bg-[#09549e]/5 dark:bg-[#226a7b]/5 shadow-sm': selectedNature === option.value,
                'border-slate-200 dark:border-zinc-800 bg-slate-50/50 dark:bg-zinc-950/50': selectedNature !== option.value
              }">
              <input type="radio" formControlName="nature" [value]="option.value" class="hidden" />
              
              <!-- Radio Circle -->
              <div class="w-5 h-5 rounded-full border-2 flex items-center justify-center flex-shrink-0 transition-colors"
                [ngClass]="{
                  'border-[#09549e]': selectedNature === option.value,
                  'border-slate-300 dark:border-zinc-700': selectedNature !== option.value
                }">
                @if (selectedNature === option.value) {
                  <div class="w-2.5 h-2.5 rounded-full bg-[#09549e]"></div>
                }
              </div>

              <!-- Icon -->
              <div class="w-10 h-10 rounded-xl flex items-center justify-center flex-shrink-0"
                [ngClass]="{
                  'bg-[#09549e]/10 text-[#09549e]': selectedNature === option.value,
                  'bg-slate-100 dark:bg-zinc-800 text-onas-text-muted': selectedNature !== option.value
                }">
                <i [class]="option.icon + ' text-lg'"></i>
              </div>

              <!-- Labels -->
              <div class="flex flex-col gap-1 text-center">
                <span class="text-xs font-black text-onas-text-title">
                  {{ option.label | translate }}
                </span>
                <span class="text-[10px] text-onas-text-body leading-normal">
                  {{ option.desc | translate }}
                </span>
              </div>
            </label>
          }
        </div>

        <!-- Conditional Options for Premier Branchement -->
        @if (selectedNature === 'SIMPLE_BRANCHEMENT') {
          <div class="flex flex-col gap-3 p-4 bg-slate-50 dark:bg-zinc-950 rounded-xl border border-slate-100 dark:border-zinc-900">
            <span class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest">
              {{ 'branchement.sonede_option.label' | translate }}*
            </span>
            <div class="flex flex-col sm:flex-row gap-4">
              <label class="flex items-center gap-3 p-3 rounded-lg border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 flex-1 cursor-pointer hover:border-[#09549e]/30">
                <input type="radio" formControlName="optionSonede" value="EXISTANT" class="accent-[#09549e]" />
                <span class="text-xs font-bold text-onas-text-title">{{ 'branchement.sonede_option.existant' | translate }}</span>
              </label>
              <label class="flex items-center gap-3 p-3 rounded-lg border border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 flex-1 cursor-pointer hover:border-[#09549e]/30">
                <input type="radio" formControlName="optionSonede" value="PAS_DE_BRANCHEMENT" class="accent-[#09549e]" />
                <span class="text-xs font-bold text-onas-text-title">{{ 'branchement.sonede_option.pas_de_branchement' | translate }}</span>
              </label>
            </div>
          </div>
        }

        <!-- Reference verification block (triggered on blur/Enter or format valid) -->
        @if (showReferenceInput) {
          <div class="flex flex-col gap-3 p-4 bg-slate-50 dark:bg-zinc-950 rounded-xl border border-slate-100 dark:border-zinc-900">
            <div class="flex items-center justify-between">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ getReferenceLabel() | translate }}*
              </label>
              @if (isVerificationRequired()) {
                <span class="text-[9px] text-[#09549e] font-bold italic">
                  Pressez "Entrée" ou quittez le champ pour lancer la vérification
                </span>
              }
            </div>
            
            <div class="flex flex-col sm:flex-row gap-3">
              <!-- Text input -->
              <div class="flex-grow relative">
                <p-iconfield>
                  <p-inputicon class="pi pi-search text-xs"></p-inputicon>
                  @if (selectedNature === 'SIMPLE_BRANCHEMENT') {
                    <input #referenceSonedeInput pInputText formControlName="referenceSonede" 
                      [placeholder]="'Ex: 12345678'"
                      (blur)="onReferenceTrigger()"
                      (keydown.enter)="onReferenceEnter($event)"
                      [readonly]="isReferenceReadOnly()"
                      [ngClass]="{
                        'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isReferenceReadOnly(),
                        'pr-10': !isAr() && (form.get('referenceSonede')?.value || store.verificationStatus() === 'success'),
                        'pl-10': isAr() && (form.get('referenceSonede')?.value || store.verificationStatus() === 'success')
                      }"
                      class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
                  } @else {
                    <input pInputText formControlName="referenceLotissement" 
                      [placeholder]="'Ex: 12345678'"
                      [readonly]="isReferenceReadOnly()"
                      [ngClass]="{'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isReferenceReadOnly()}"
                      class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
                  }
                </p-iconfield>
                @if (selectedNature === 'SIMPLE_BRANCHEMENT' && (form.get('referenceSonede')?.value || store.verificationStatus() === 'success')) {
                  <button type="button" (click)="clearSonedeReference()"
                    class="absolute top-1/2 -translate-y-1/2 text-slate-400 hover:text-slate-600 focus:text-slate-600 dark:text-zinc-500 dark:hover:text-zinc-300 transition-colors flex items-center justify-center w-8 h-8 rounded-full hover:bg-slate-100 dark:hover:bg-zinc-800 focus:outline-none"
                    [ngClass]="{
                      'right-2': !isAr(),
                      'left-2': isAr()
                    }"
                    [attr.aria-label]="'branchement.adresse.clear_sonede_reference' | translate">
                    <i class="pi pi-times text-[10px]"></i>
                  </button>
                }
              </div>
            </div>

            <!-- Number of Lots for Lotissement -->
            @if (selectedNature === 'LOTISSEMENT') {
              <div class="flex flex-col gap-2 mt-2">
                <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                  {{ 'branchement.adresse.nb_lots' | translate }}*
                </label>
                <p-iconfield>
                  <p-inputicon class="pi pi-list text-xs"></p-inputicon>
                  <input type="number" pInputText formControlName="nombreLots" min="1"
                    class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
                </p-iconfield>
                @if (isInvalid('nombreLots')) {
                  <p-message severity="error" variant="simple" size="small" class="ml-1">
                    {{ 'branchement.validation.nb_lots_positive' | translate }}
                  </p-message>
                }
              </div>
            }

            <!-- Validation API feedback -->
            @if (store.apiLoading()) {
              <div class="text-xs text-[#09549e] font-bold flex items-center gap-2 mt-1">
                <i class="pi pi-spin pi-spinner text-xs"></i>
                <span>{{ 'branchement.validation.checking' | translate }}</span>
              </div>
            }
            @if (store.apiError()) {
              <p-message severity="error" variant="simple" size="small" class="mt-1">
                {{ store.apiError() | translate }}
              </p-message>
            }
            @if (store.apiSuccess()) {
              <p-message severity="success" variant="simple" size="small" class="mt-1">
                {{ store.apiSuccess() | translate }}
              </p-message>
            }
          </div>
        }
      </div>

      <!-- SECTION 2: Informations Client & Adresse -->
      @if (showClientAddressBlock) {
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 flex flex-col gap-6 animate-fadein">
          <div class="flex items-center gap-3 pb-3 border-b border-slate-100 dark:border-zinc-800">
            <div class="w-8 h-8 rounded-lg bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center font-bold text-sm">
              2
            </div>
            <h3 class="text-sm font-black text-onas-text-title uppercase tracking-wider">
              {{ 'branchement.client.title' | translate }} & {{ 'branchement.adresse.title' | translate }}
            </h3>
          </div>

          <p-fluid class="grid grid-cols-1 md:grid-cols-2 gap-6">
            
            @if ((store.formData().optionSonede === 'EXISTANT' || store.formData().referenceSonede || store.formData().proprietaire) && store.formData().proprietaire) {
              <!-- Propriétaire -->
              <div class="col-span-1 md:col-span-2 flex flex-col gap-2 animate-fadein">
                <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                  {{ 'branchement.client.sonede_owner' | translate }}
                </label>
                <p-iconfield>
                  <p-inputicon class="pi pi-user text-xs"></p-inputicon>
                  <input pInputText [value]="store.formData().proprietaire" 
                    readonly
                    class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3 bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed" />
                </p-iconfield>
              </div>
            }

            <!-- Prénom -->
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.client.prenom' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-user text-xs"></p-inputicon>
                <input pInputText formControlName="prenom" 
                  [readonly]="isPrenomNomReadOnly()"
                  [ngClass]="{'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isPrenomNomReadOnly()}"
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('prenom')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ 'error.msg-err-champs-obl' | translate }}
                </p-message>
              }
            </div>

            <!-- Nom -->
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.client.nom' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-user text-xs"></p-inputicon>
                <input pInputText formControlName="nom" 
                  [readonly]="isPrenomNomReadOnly()"
                  [ngClass]="{'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isPrenomNomReadOnly()}"
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('nom')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ 'error.msg-err-champs-obl' | translate }}
                </p-message>
              }
            </div>


            <!-- CIN -->
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.client.cin' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-id-card text-xs"></p-inputicon>
                <input pInputText formControlName="cin" 
                  [readonly]="isCinReadOnly()"
                  [ngClass]="{'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isCinReadOnly()}"
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('cin')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ 'error.msg-err-champs-obl' | translate }}
                </p-message>
              }
              @if (isFieldMissingFromSic('cin')) {
                <span class="text-xs text-amber-600 dark:text-amber-500 flex items-center gap-1 mt-1">
                  <i class="pi pi-info-circle text-[10px]"></i>
                  {{ 'branchement.validation.sic_field_missing' | translate }}
                </span>
              }
            </div>

            <!-- Téléphone -->
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.client.phone' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-phone text-xs"></p-inputicon>
                <input pInputText formControlName="telephone" 
                  [readonly]="isTelephoneReadOnly()"
                  (click)="requestTelephoneEdit()"
                  [ngClass]="{
                    'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isTelephoneReadOnly() && !isSicSuccess(), 
                    'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-pointer': isTelephoneReadOnly() && isSicSuccess()
                  }"
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('telephone')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ 'error.msg-err-champs-obl' | translate }}
                </p-message>
              }
              @if (isFieldMissingFromSic('telephone')) {
                <span class="text-xs text-amber-600 dark:text-amber-500 flex items-center gap-1 mt-1">
                  <i class="pi pi-info-circle text-[10px]"></i>
                  {{ 'branchement.validation.sic_field_missing' | translate }}
                </span>
              }
            </div>

            <!-- Email -->
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.client.email' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-envelope text-xs"></p-inputicon>
                <input pInputText formControlName="email" 
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('email')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ (form.get('email')?.errors?.['required'] ? 'error.msg-err-champs-obl' : 'err_email_input') | translate }}
                </p-message>
              }
              @if (isFieldMissingFromSic('email')) {
                <span class="text-xs text-amber-600 dark:text-amber-500 flex items-center gap-1 mt-1">
                  <i class="pi pi-info-circle text-[10px]"></i>
                  {{ 'branchement.validation.sic_field_missing' | translate }}
                </span>
              }
            </div>

            <!-- Code postal -->
            <div class="flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.adresse.zip' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-envelope text-xs"></p-inputicon>
                <input pInputText formControlName="codePostal" 
                  [readonly]="isCodePostalReadOnly()"
                  [ngClass]="{'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isCodePostalReadOnly()}"
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('codePostal')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ 'error.msg-err-champs-obl' | translate }}
                </p-message>
              }
              @if (isFieldMissingFromSic('codePostal')) {
                <span class="text-xs text-amber-600 dark:text-amber-500 flex items-center gap-1 mt-1">
                  <i class="pi pi-info-circle text-[10px]"></i>
                  {{ 'branchement.validation.sic_field_missing' | translate }}
                </span>
              }

              <!-- Arrondissement resolution state and helper info -->
              @if (arrondissementLoading) {
                <span class="text-[11px] text-[#09549e] dark:text-[#226a7b] flex items-center gap-1.5 mt-1 ml-1">
                  <i class="pi pi-spin pi-spinner text-xs"></i>
                  {{ 'branchement.arrondissement.loading' | translate }}
                </span>
              } @else if (arrondissementMessage) {
                <span class="text-[11px] font-semibold flex items-center gap-1.5 mt-1 ml-1"
                  [ngClass]="{
                    'text-amber-600 dark:text-amber-500': arrondissementMessage.includes('compétent') || arrondissementMessage.includes('Erreur') || arrondissementMessage.includes('خطأ') || arrondissementMessage.includes('الافتراضية'),
                    'text-emerald-600 dark:text-emerald-500': !arrondissementMessage.includes('compétent') && !arrondissementMessage.includes('Erreur') && !arrondissementMessage.includes('خطأ') && !arrondissementMessage.includes('الافتراضية')
                  }">
                  <i class="pi" 
                    [ngClass]="{
                      'pi-check-circle': !arrondissementMessage.includes('compétent') && !arrondissementMessage.includes('Erreur') && !arrondissementMessage.includes('خطأ') && !arrondissementMessage.includes('الافتراضية'),
                      'pi-info-circle': arrondissementMessage.includes('compétent') || arrondissementMessage.includes('الافتراضية'),
                      'pi-exclamation-triangle': arrondissementMessage.includes('Erreur') || arrondissementMessage.includes('خطأ')
                    }"></i>
                  {{ arrondissementMessage }}
                </span>
              }
            </div>

            <!-- Adresse complète -->
            <div class="col-span-1 md:col-span-2 flex flex-col gap-2">
              <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase tracking-widest ml-1">
                {{ 'branchement.adresse.label' | translate }}*
              </label>
              <p-iconfield>
                <p-inputicon class="pi pi-map-marker text-xs"></p-inputicon>
                <input pInputText formControlName="adresse" 
                  [readonly]="isAdresseReadOnly()"
                  [ngClass]="{'bg-slate-50 dark:bg-zinc-950 text-slate-500 cursor-not-allowed': isAdresseReadOnly()}"
                  class="w-full rounded-xl border-slate-200 dark:border-zinc-800 py-3" />
              </p-iconfield>
              @if (isInvalid('adresse')) {
                <p-message severity="error" variant="simple" size="small" class="ml-1">
                  {{ 'error.msg-err-champs-obl' | translate }}
                </p-message>
              }
              @if (isFieldMissingFromSic('adresse')) {
                <span class="text-xs text-amber-600 dark:text-amber-500 flex items-center gap-1 mt-1">
                  <i class="pi pi-info-circle text-[10px]"></i>
                  {{ 'branchement.validation.sic_field_missing' | translate }}
                </span>
              }
            </div>

          </p-fluid>
        </div>
      }

      <!-- SECTION 3: Catégorie de branchement (RadioButtons) -->
      @if (showCategoryBlock) {
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 flex flex-col gap-6 animate-fadein">
          <div class="flex items-center gap-3 pb-3 border-b border-slate-100 dark:border-zinc-800">
            <div class="w-8 h-8 rounded-lg bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center font-bold text-sm">
              3
            </div>
            <h3 class="text-sm font-black text-onas-text-title uppercase tracking-wider">
              {{ 'branchement.works.cat' | translate }}
            </h3>
          </div>

          <!-- Category Selection via Radio Cards -->
          @if (selectedNature === 'LOTISSEMENT') {
            <label class="flex items-center gap-3 p-3.5 rounded-xl border border-[#09549e] dark:border-[#226a7b] bg-[#09549e]/5 dark:bg-[#226a7b]/5 text-[#09549e] dark:text-[#226a7b] font-black cursor-default w-full">
              <input type="radio" formControlName="categorie" value="LOTISSEMENT" class="accent-[#09549e] w-4 h-4 cursor-default" />
              <span class="text-xs font-bold">{{ 'branchement.cat_list.lotissement' | translate }}</span>
            </label>
          } @else {
            <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-3 gap-3">
              @for (opt of categorieOptions; track opt.value) {
                <label 
                  class="flex items-center gap-3 p-3.5 rounded-xl border cursor-pointer transition-all hover:bg-slate-50 dark:hover:bg-zinc-800/50"
                  [ngClass]="{
                    'border-[#09549e] dark:border-[#226a7b] bg-[#09549e]/5 dark:bg-[#226a7b]/5 text-[#09549e] dark:text-[#226a7b] font-black': form.get('categorie')?.value === opt.value,
                    'border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 text-onas-text-title': form.get('categorie')?.value !== opt.value
                  }">
                  <input type="radio" formControlName="categorie" [value]="opt.value" class="accent-[#09549e] w-4 h-4 cursor-pointer" />
                  <span class="text-xs font-bold">{{ opt.label | translate }}</span>
                </label>
              }
            </div>
          }
        </div>
      }

      <!-- SECTION 4: Exécution des travaux (RadioButtons) -->
      @if (showExecutionBlock) {
        <div class="bg-white dark:bg-zinc-900 rounded-2xl border border-slate-200 dark:border-zinc-800 p-6 flex flex-col gap-6 animate-fadein">
          <div class="flex items-center gap-3 pb-3 border-b border-slate-100 dark:border-zinc-800">
            <div class="w-8 h-8 rounded-lg bg-[#09549e]/10 text-[#09549e] dark:text-[#226a7b] dark:bg-[#226a7b]/10 flex items-center justify-center font-bold text-sm">
              4
            </div>
            <h3 class="text-sm font-black text-onas-text-title uppercase tracking-wider">
              {{ 'branchement.works.exec' | translate }}
            </h3>
          </div>

          <!-- Execution Selection via Radio Cards -->
          <div class="flex flex-col sm:flex-row gap-4">
            @for (opt of executionOptions; track opt.value) {
              <label 
                class="flex items-center gap-3 p-4 rounded-xl border cursor-pointer transition-all hover:bg-slate-50 dark:hover:bg-zinc-800/50 flex-1"
                [ngClass]="{
                  'border-[#09549e] dark:border-[#226a7b] bg-[#09549e]/5 dark:bg-[#226a7b]/5 text-[#09549e] dark:text-[#226a7b] font-black': form.get('execution')?.value === opt.value,
                  'border-slate-200 dark:border-zinc-800 bg-white dark:bg-zinc-900 text-onas-text-title': form.get('execution')?.value !== opt.value
                }">
                <input type="radio" formControlName="execution" [value]="opt.value" class="accent-[#09549e] w-4 h-4 cursor-pointer" />
                <span class="text-xs font-bold">{{ opt.label | translate }}</span>
              </label>
            }
          </div>
        </div>
      }

    </div>
  `
})
export class StepInformationsComponent implements OnInit {
  @ViewChild('referenceSonedeInput', { read: ElementRef }) referenceSonedeInput?: ElementRef<HTMLInputElement>;
  protected lastVerifiedSonedeReference = '';

  private fb = inject(FormBuilder);
  protected store = inject(BranchementStore);
  private confirmationService = inject(ConfirmationService);
  private translate = inject(TranslateService);
  private cdr = inject(ChangeDetectorRef);
  private branchementService = inject(BranchementService);

  protected isTelephoneEditable = true;
  protected isEmailEditable = true;
  protected telephoneEditConfirmed = false;
  protected emailEditConfirmed = false;
  protected arrondissementLoading = false;
  protected arrondissementMessage = '';

  protected form: FormGroup = this.fb.group({
    nature: ['SIMPLE_BRANCHEMENT', Validators.required],
    optionSonede: ['EXISTANT'],
    referenceSonede: [''],
    referenceOnas: [''],
    referenceLotissement: [''],
    nombreLots: [null],
    prenom: ['', Validators.required],
    nom: ['', Validators.required],
    cin: ['', Validators.required],
    telephone: ['', [Validators.required, Validators.pattern(/^[0-9]+$/)]],
    email: ['', [Validators.required, Validators.email]],
    codePostal: ['', Validators.required],
    adresse: ['', Validators.required],
    categorie: ['PARTICULIER_DOMESTIQUE', Validators.required],
    execution: ['ONAS', Validators.required],
    codeArrondissement: ['', Validators.required],
    proprietaire: [''],
    codeType: ['']
  });

  protected natureOptions = [
    {
      value: 'SIMPLE_BRANCHEMENT' as NatureDemande,
      label: 'branchement.nature.premier',
      desc: 'branchement.nature.premier_desc',
      icon: 'pi pi-plus-circle'
    },
    {
      value: 'LOTISSEMENT' as NatureDemande,
      label: 'branchement.nature.lotissement',
      desc: 'branchement.nature.lotissement_desc',
      icon: 'pi pi-building'
    }
  ];

  protected categorieOptions = [
    { value: 'PARTICULIER_DOMESTIQUE' as CategorieBranchement, label: 'branchement.cat_list.particulier_domestique' },
    { value: 'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES' as CategorieBranchement, label: 'branchement.cat_list.industriel_touristique_activitypolluantes' },
    { value: 'ADMINISTRATION_BONCOMMANDE' as CategorieBranchement, label: 'branchement.cat_list.administration_boncommande' }
  ];

  protected executionOptions = [
    { value: 'ONAS' as ExecutionTravaux, label: 'branchement.works.exec_onas' },
    { value: 'CLIENT_CONTROLE_ONAS' as ExecutionTravaux, label: 'branchement.works.exec_client' }
  ];

  constructor() {
    effect(() => {
      if (this.store.validationTriggered() > 0 && this.store.currentStep() === 0) {
        this.form.markAllAsTouched();
      }
    });

    // React to changes in form data prefilled from store (e.g. from service fetch success)
    effect(() => {
      const status = this.store.verificationStatus();
      this.updateFieldsValidatorsAndFlags();
      this.updateValidity();

      if (status === 'success') {
        const storeData = untracked(() => this.store.formData());
        this.lastVerifiedSonedeReference = storeData.referenceSonede || '';
        this.form.patchValue({
          prenom: storeData.prenom || '',
          nom: storeData.nom || '',
          cin: storeData.cin || '',
          telephone: storeData.telephone || '',
          email: storeData.email || '',
          adresse: storeData.adresse || '',
          codePostal: storeData.codePostal || '',
          proprietaire: storeData.proprietaire || '',
          codeArrondissement: storeData.codeArrondissement || ''
        }, { emitEvent: false });

        if (storeData.codeArrondissement) {
          if (storeData.codeArrondissement === 'DEFAULT_CODE') {
            this.arrondissementMessage = this.translate.instant('branchement.arrondissement.fallback_info') || 
              'Votre demande sera affectée automatiquement au service compétent.';
          } else {
            this.arrondissementMessage = `Arrondissement affecté : ${storeData.codeArrondissement}`;
          }
        } else {
          this.arrondissementMessage = '';
        }

        this.updateFieldsValidatorsAndFlags();
        this.updateValidity();
      }
    });
  }

  ngOnInit() {
    // Subscribe to referenceSonede to invalidate if changed after success
    this.form.get('referenceSonede')?.valueChanges.subscribe(currentValue => {
      if (
        this.lastVerifiedSonedeReference &&
        currentValue !== this.lastVerifiedSonedeReference
      ) {
        this.invalidateSonedeVerification();
      }
    });

    // 1. Detect Nature
    const currentData = this.store.formData();
    const nature = currentData.nature || 'SIMPLE_BRANCHEMENT';

    // 2. Configure relevant validators
    this.applyValidators(nature, currentData.optionSonede, false);

    // 3. Patch values
    this.form.patchValue(currentData, { emitEvent: false });

    // 4. Set categorie = LOTISSEMENT if LOTISSEMENT
    const catCtrl = this.form.get('categorie');
    const codeTypeCtrl = this.form.get('codeType');
    if (nature === 'LOTISSEMENT') {
      catCtrl?.enable({ emitEvent: false });
      catCtrl?.setValue('LOTISSEMENT', { emitEvent: false });
      catCtrl?.setValidators([Validators.required]);
      catCtrl?.updateValueAndValidity({ emitEvent: false });
      catCtrl?.markAsTouched();
      catCtrl?.markAsDirty();

      codeTypeCtrl?.setValue('LOTISSEMENT_GEN', { emitEvent: false });

      this.store.updatePartialData({
        nature: 'LOTISSEMENT',
        categorie: 'LOTISSEMENT',
        codeType: 'LOTISSEMENT_GEN'
      });
    } else {
      // Check for legacy/obsolete categories in drafts
      const validNewCategories = ['PARTICULIER_DOMESTIQUE', 'INDUSTRIEL_TOURISTIQUE_ACTIVITYPOLLUANTES', 'ADMINISTRATION_BONCOMMANDE'];
      if (currentData.categorie && !validNewCategories.includes(currentData.categorie)) {
        // Force user to re-select one of the new categories
        this.form.get('categorie')?.setValue(null, { emitEvent: false });
        setTimeout(() => {
          this.confirmationService.confirm({
            message: this.translate.instant('branchement.validation.legacy_category_warn') || 'Cette demande utilise une ancienne catégorie de branchement obsolète. Veuillez sélectionner une nouvelle catégorie valide pour mettre à jour la liste des pièces requises.',
            header: 'Catégorie obsolète',
            icon: 'pi pi-exclamation-triangle',
            acceptLabel: 'D\'accord',
            rejectVisible: false,
            accept: () => {
              this.form.get('categorie')?.markAsTouched();
            }
          });
        }, 300);
      }
    }

    // 5. Update validity
    this.form.updateValueAndValidity({ emitEvent: false });
    this.updateValidity();

    // 6. Synchronize store
    this.store.updatePartialData(this.form.getRawValue());
    
    if (currentData.codeArrondissement) {
      if (currentData.codeArrondissement === 'DEFAULT_CODE') {
        this.arrondissementMessage = this.translate.instant('branchement.arrondissement.fallback_info') || 
          'Votre demande sera affectée automatiquement au service compétent.';
      } else {
        this.arrondissementMessage = `Arrondissement affecté : ${currentData.codeArrondissement}`;
      }
    }

    this.cdr.markForCheck();

    // Subscribe specifically to codePostal changes to resolve arrondissement code postal
    const postalCodeCtrl = this.form.get('codePostal');
    if (postalCodeCtrl) {
      postalCodeCtrl.valueChanges.pipe(
        debounceTime(300),
        distinctUntilChanged(),
        switchMap(code => {
          const nature = this.form.get('nature')?.value;
          const optionSonede = this.form.get('optionSonede')?.value;
          
          // Skip if OptionSonede = EXISTANT (arrondissement comes from SIC and is read-only)
          if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
            return of(null);
          }

          if (!code || code.trim() === '') {
            this.form.get('codeArrondissement')?.setValue('', { emitEvent: false });
            this.store.updatePartialData({ codeArrondissement: '' });
            this.arrondissementLoading = false;
            this.arrondissementMessage = '';
            this.cdr.markForCheck();
            return of(null);
          }

          // Clear previous CodeArrondissement immediately and set loading state
          this.form.get('codeArrondissement')?.setValue('', { emitEvent: false });
          this.store.updatePartialData({ codeArrondissement: '' });
          this.arrondissementLoading = true;
          this.arrondissementMessage = '';
          this.cdr.markForCheck();

          return this.branchementService.resolveArrondissement(code.trim()).pipe(
            catchError(err => {
              console.error('Arrondissement resolution failed:', err);
              return of({
                success: false,
                codePostal: code.trim(),
                codeArrondissement: '',
                libelle: undefined as string | undefined,
                usedDefault: undefined as boolean | undefined,
                message: err?.error?.message || 'Erreur lors de la résolution.'
              });
            })
          );
        })
      ).subscribe(res => {
        this.arrondissementLoading = false;
        if (res) {
          if (res.success && res.codeArrondissement) {
            this.form.get('codeArrondissement')?.setValue(res.codeArrondissement, { emitEvent: true });
            this.store.updatePartialData({ codeArrondissement: res.codeArrondissement });
            
            if (res.usedDefault) {
              this.arrondissementMessage = this.translate.instant('branchement.arrondissement.fallback_info') || 
                'Votre demande sera affectée automatiquement au service compétent.';
            } else {
              this.arrondissementMessage = res.libelle ? `${res.libelle}` : '';
            }
          } else {
            this.form.get('codeArrondissement')?.setValue('', { emitEvent: true });
            this.store.updatePartialData({ codeArrondissement: '' });
            this.arrondissementMessage = this.translate.instant('branchement.arrondissement.error') || 
              'Erreur: Aucun arrondissement trouvé.';
          }
        }
        this.updateValidity();
        this.cdr.markForCheck();
      });
    }

    // Subscribe to form value changes
    this.form.valueChanges.subscribe(val => {
      this.store.updatePartialData(this.form.getRawValue());
      this.updateValidity();

      // Diagnostic logs for development
      console.log('--- Form Status Diagnostic ---');
      console.log('Form status:', this.form.status);
      console.log('Form invalid:', this.form.invalid);
      console.log('Nature:', val.nature);
      console.log('Categorie:', val.categorie);
      console.log('CodeType:', val.codeType);
      console.log('NombreLots:', val.nombreLots);
      console.log('Computed Button CanGoNext:', this.store.canGoNext());
      
      const invalidControls = Object.keys(this.form.controls)
        .filter(key => this.form.get(key)?.invalid)
        .map(key => ({
          key,
          value: this.form.get(key)?.value,
          errors: this.form.get(key)?.errors
        }));
      console.log('Invalid Controls:', invalidControls);
      console.log('------------------------------');

      // Auto-trigger verification when reference reaches valid standard length (e.g. 8 digits)
      if (val.nature === 'SIMPLE_BRANCHEMENT' && val.optionSonede === 'EXISTANT') {
        const ref = val.referenceSonede;
        if (ref && ref.trim().length === 8 && this.store.verificationStatus() === 'idle' && !this.store.apiLoading()) {
          this.verifyReference();
        }
      }
    });

    // Subscribe specifically to nature changes to apply validators and reset some fields
    this.form.get('nature')?.valueChanges.subscribe(nat => {
      this.store.clearApiMessages();
      this.store.unlockFields();

      const categoryCtrl = this.form.get('categorie');
      const codeTypeCtrl = this.form.get('codeType');
      const optionSonedeCtrl = this.form.get('optionSonede');

      if (nat === 'LOTISSEMENT') {
        categoryCtrl?.enable({ emitEvent: false });
        categoryCtrl?.setValue('LOTISSEMENT', { emitEvent: false });
        categoryCtrl?.setValidators([Validators.required]);
        categoryCtrl?.updateValueAndValidity({ emitEvent: false });
        categoryCtrl?.markAsTouched();
        categoryCtrl?.markAsDirty();

        codeTypeCtrl?.setValue('LOTISSEMENT_GEN', { emitEvent: false });

        // Update validators first (passing natureChanged = true, optionSonede = undefined)
        this.applyValidators(nat, undefined, true, true);
        this.updateFieldsValidatorsAndFlags();

        this.store.updatePartialData({
          nature: 'LOTISSEMENT',
          categorie: 'LOTISSEMENT',
          codeType: 'LOTISSEMENT_GEN'
        });
      } else {
        categoryCtrl?.enable({ emitEvent: false });
        categoryCtrl?.setValue(null, { emitEvent: false });
        categoryCtrl?.setValidators([Validators.required]);
        categoryCtrl?.updateValueAndValidity({ emitEvent: false });
        
        optionSonedeCtrl?.enable({ emitEvent: false });
        optionSonedeCtrl?.setValue('EXISTANT', { emitEvent: false });

        codeTypeCtrl?.setValue('', { emitEvent: false });

        // Update validators first (passing natureChanged = true, optionSonede = 'EXISTANT')
        this.applyValidators(nat, 'EXISTANT', true, true);
        this.updateFieldsValidatorsAndFlags();

        this.store.updatePartialData({
          nature: nat,
          categorie: undefined,
          optionSonede: 'EXISTANT',
          codeType: ''
        });
      }

      this.form.updateValueAndValidity({ emitEvent: true });
      this.updateValidity();
      this.cdr.markForCheck();
    });

    // Subscribe to optionSonede changes
    this.form.get('optionSonede')?.valueChanges.subscribe(opt => {
      this.store.clearApiMessages();
      this.store.unlockFields();

      this.form.patchValue({
        codePostal: '',
        codeArrondissement: ''
      }, { emitEvent: false });
      this.arrondissementMessage = '';

      this.applyValidators(this.form.get('nature')?.value, opt, true, false);
      this.updateFieldsValidatorsAndFlags();
      this.form.updateValueAndValidity({ emitEvent: true });
      this.updateValidity();
      this.cdr.markForCheck();
    });
  }

  get selectedNature(): NatureDemande {
    return this.form.get('nature')?.value;
  }

  get selectedOptionSonede(): OptionSonede {
    return this.form.get('optionSonede')?.value;
  }

  get showReferenceInput(): boolean {
    const nature = this.selectedNature;
    return (
      (nature === 'SIMPLE_BRANCHEMENT' && this.selectedOptionSonede === 'EXISTANT') ||
      nature === 'LOTISSEMENT'
    );
  }

  isVerificationRequired(): boolean {
    const nature = this.selectedNature;
    return (
      (nature === 'SIMPLE_BRANCHEMENT' && this.selectedOptionSonede === 'EXISTANT')
    );
  }

  getReferenceControlName(): string {
    const nature = this.selectedNature;
    if (nature === 'SIMPLE_BRANCHEMENT') return 'referenceSonede';
    return 'referenceLotissement';
  }

  getReferenceLabel(): string {
    const ctrlName = this.getReferenceControlName();
    return `branchement.adresse.${ctrlName === 'referenceSonede' ? 'ref_sonede' : ctrlName === 'referenceOnas' ? 'ref_onas' : 'ref_lot'}`;
  }

  isReferenceValid(): boolean {
    const ctrlName = this.getReferenceControlName();
    const ctrl = this.form.get(ctrlName);
    return ctrl ? ctrl.valid && ctrl.value && ctrl.value.trim().length > 0 : false;
  }

  verifyReference() {
    this.store.clearApiMessages();
    const nature = this.selectedNature;
    if (nature === 'SIMPLE_BRANCHEMENT') {
      const ref = this.form.get('referenceSonede')?.value;
      this.store.checkSonedeRef(ref);
    }
  }

  clearSonedeReference(): void {
    this.form.get('referenceSonede')?.setValue('', { emitEvent: false });
    this.lastVerifiedSonedeReference = '';
    this.store.clearSonedeVerification();

    this.store.updatePartialData({
      prenom: '',
      nom: '',
      cin: '',
      telephone: '',
      email: '',
      adresse: '',
      codePostal: '',
      proprietaire: '',
      codeArrondissement: '',
      referenceSonede: ''
    });

    this.form.patchValue({
      prenom: '',
      nom: '',
      cin: '',
      telephone: '',
      email: '',
      adresse: '',
      codePostal: '',
      proprietaire: '',
      codeArrondissement: ''
    }, { emitEvent: false });

    this.arrondissementMessage = '';
    this.updateFieldsValidatorsAndFlags();
    this.updateValidity();

    this.form.markAsPristine();
    this.form.markAsUntouched();

    this.cdr.markForCheck();

    queueMicrotask(() => {
      this.referenceSonedeInput?.nativeElement.focus();
    });
  }

  invalidateSonedeVerification(): void {
    this.lastVerifiedSonedeReference = '';
    this.store.clearApiMessages();
    this.store.unlockFields();

    this.store.updatePartialData({
      prenom: '',
      nom: '',
      cin: '',
      telephone: '',
      email: '',
      adresse: '',
      codePostal: '',
      proprietaire: '',
      codeArrondissement: ''
    });

    this.form.patchValue({
      prenom: '',
      nom: '',
      cin: '',
      telephone: '',
      email: '',
      adresse: '',
      codePostal: '',
      proprietaire: '',
      codeArrondissement: ''
    }, { emitEvent: false });

    this.arrondissementMessage = '';
    this.updateFieldsValidatorsAndFlags();
    this.updateValidity();
    this.cdr.markForCheck();
  }

  protected isAr(): boolean {
    return this.translate.currentLang === 'ar';
  }

  onReferenceTrigger() {
    if (this.isReferenceValid() && this.store.verificationStatus() === 'idle' && !this.store.apiLoading()) {
      this.verifyReference();
    }
  }

  onReferenceEnter(event: any) {
    event.preventDefault(); // Prevent standard form submit behavior
    if (this.isReferenceValid() && !this.store.apiLoading()) {
      this.verifyReference();
    }
  }

  unlockPrefilledFields() {
    this.store.unlockFields();
  }

  // Progressive Display Triggers (based on business conditions, not previous block validity - Issue 3)
  get showClientAddressBlock(): boolean {
    const nature = this.selectedNature;
    if (!nature) return false;

    // Always show sections on nature selected, so the user can go back and edit fields freely
    // (except when verification is pending on existant references, but once checked or typed we reveal)
    return true;
  }

  get showCategoryBlock(): boolean {
    const nature = this.selectedNature;
    return !!nature;
  }

  get showExecutionBlock(): boolean {
    const nature = this.selectedNature;
    return !!nature;
  }

  private applyValidators(nature?: NatureDemande, optionSonede?: OptionSonede, resetValues = true, natureChanged = false) {
    const refSonedeCtrl = this.form.get('referenceSonede');
    const refOnasCtrl = this.form.get('referenceOnas');
    const refLotCtrl = this.form.get('referenceLotissement');
    const nbLotsCtrl = this.form.get('nombreLots');
    const optSonedeCtrl = this.form.get('optionSonede');

    if (resetValues) {
      if (isLotissement(nature)) {
        refSonedeCtrl?.setValue('', { emitEvent: false });
        refOnasCtrl?.setValue('', { emitEvent: false });
      } else {
        refLotCtrl?.setValue('', { emitEvent: false });
        nbLotsCtrl?.setValue(null, { emitEvent: false });
      }
    }

    // Clear all validators
    refSonedeCtrl?.clearValidators();
    refOnasCtrl?.clearValidators();
    refLotCtrl?.clearValidators();
    nbLotsCtrl?.clearValidators();
    optSonedeCtrl?.clearValidators();

    // Clear client/address data ONLY if nature actually changed (unless locked)
    if (natureChanged && !this.store.isLockedFields()) {
      this.form.patchValue({
        prenom: '',
        nom: '',
        cin: '',
        telephone: '',
        email: '',
        adresse: '',
        codePostal: '',
        codeArrondissement: '',
        proprietaire: ''
      }, { emitEvent: false });
    }

    if (requiresSonedeReference(nature, optionSonede)) {
      optSonedeCtrl?.enable({ emitEvent: false });
      refSonedeCtrl?.enable({ emitEvent: false });
      refSonedeCtrl?.setValidators([Validators.required]);

      refLotCtrl?.disable({ emitEvent: false });
      nbLotsCtrl?.disable({ emitEvent: false });
    } else if (isLotissement(nature)) {
      refLotCtrl?.enable({ emitEvent: false });
      refLotCtrl?.setValidators([Validators.required]);
      
      nbLotsCtrl?.enable({ emitEvent: false });
      nbLotsCtrl?.setValidators([Validators.required, Validators.min(1), Validators.pattern(/^[1-9]\d*$/)]);

      // Clear & Disable irrelevant SONEDE fields when nature is LOTISSEMENT
      optSonedeCtrl?.disable({ emitEvent: false });
      optSonedeCtrl?.setValue(null, { emitEvent: false });
      refSonedeCtrl?.disable({ emitEvent: false });
      refSonedeCtrl?.setValue('', { emitEvent: false });
    } else {
      // SIMPLE_BRANCHEMENT with optionSonede PAS_DE_BRANCHEMENT
      optSonedeCtrl?.enable({ emitEvent: false });
      refSonedeCtrl?.disable({ emitEvent: false });
      refSonedeCtrl?.setValue('', { emitEvent: false });

      refLotCtrl?.disable({ emitEvent: false });
      nbLotsCtrl?.disable({ emitEvent: false });
    }

    refSonedeCtrl?.updateValueAndValidity({ emitEvent: false });
    refOnasCtrl?.updateValueAndValidity({ emitEvent: false });
    refLotCtrl?.updateValueAndValidity({ emitEvent: false });
    nbLotsCtrl?.updateValueAndValidity({ emitEvent: false });
    optSonedeCtrl?.updateValueAndValidity({ emitEvent: false });

    // Update validity in the store
    this.updateValidity();
  }

  isFieldsReadOnly(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;

    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      return this.store.verificationStatus() !== 'success' || this.store.isLockedFields();
    }

    return this.store.isLockedFields();
  }

  private updateValidity() {
    const isFormValid = this.form.valid;
    const nature = this.form.get('nature')?.value;
    const optionSonede = this.form.get('optionSonede')?.value;

    let isStepValid = isFormValid;
    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      isStepValid = isFormValid && this.store.verificationStatus() === 'success';
    }



    this.store.updateStepValidity(0, isStepValid);
  }

  isInvalid(controlName: string): boolean {
    const control = this.form.get(controlName);
    return !!(control && control.invalid && (control.dirty || control.touched));
  }

  isReferenceReadOnly(): boolean {
    if (this.selectedNature === 'LOTISSEMENT') {
      return false;
    }
    return this.isSicSuccess();
  }

  isSicSuccess(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;
    return nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT' && this.store.verificationStatus() === 'success';
  }

  isProprietaireReadOnly(): boolean {
    if (!this.isSicSuccess()) return false;
    return !!this.store.formData().proprietaire;
  }

  isPrenomNomReadOnly(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;
    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      if (this.store.verificationStatus() !== 'success') return true;
      return false; // editable when proprietaire is missing and lookup is successful
    }
    return false;
  }

  isCinReadOnly(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;
    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      if (this.store.verificationStatus() !== 'success') return true;
      return !!this.store.formData().cin; // readonly if returned (prefilled)
    }
    return false;
  }

  isAdresseReadOnly(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;
    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      if (this.store.verificationStatus() !== 'success') return true;
      return !!this.store.formData().adresse;
    }
    return false;
  }

  isCodePostalReadOnly(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;
    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      if (this.store.verificationStatus() !== 'success') return true;
      return !!this.store.formData().codePostal;
    }
    return false;
  }

  isTelephoneReadOnly(): boolean {
    const nature = this.selectedNature;
    const optionSonede = this.selectedOptionSonede;
    if (nature === 'SIMPLE_BRANCHEMENT' && optionSonede === 'EXISTANT') {
      if (this.store.verificationStatus() !== 'success') return true;
      return !!this.store.formData().telephone && !this.isTelephoneEditable;
    }
    return false;
  }

  isEmailReadOnly(): boolean {
    return false;
  }

  isFieldMissingFromSic(fieldName: string): boolean {
    if (!this.isSicSuccess()) return false;
    const storeData = this.store.formData();
    return !storeData[fieldName as keyof typeof storeData];
  }

  requestTelephoneEdit() {
    if (this.isTelephoneReadOnly() && this.isSicSuccess()) {
      this.confirmationService.confirm({
        message: this.translate.instant('branchement.validation.confirm_modify_sic') || 'Cette information provient du SIC. Voulez-vous vraiment la modifier ?',
        header: 'Confirmation',
        icon: 'pi pi-exclamation-triangle',
        acceptLabel: this.translate.instant('btn_valider') || 'Oui',
        rejectLabel: this.translate.instant('btn_annuler') || 'Non',
        accept: () => {
          this.isTelephoneEditable = true;
          this.telephoneEditConfirmed = true;
        }
      });
    }
  }

  requestEmailEdit() {
    // Email is now always editable and does not require confirmation
  }


  updateFieldsValidatorsAndFlags() {
    const isSic = this.isSicSuccess();
    const storeData = this.store.formData();

    const prenomCtrl = this.form.get('prenom');
    const nomCtrl = this.form.get('nom');
    const proprietaireCtrl = this.form.get('proprietaire');

    prenomCtrl?.setValidators([Validators.required]);
    nomCtrl?.setValidators([Validators.required]);
    proprietaireCtrl?.clearValidators();

    if (isSic) {
      if (storeData.telephone) {
        if (this.isTelephoneEditable && !this.telephoneEditConfirmed) {
          this.isTelephoneEditable = false;
        }
      } else {
        this.isTelephoneEditable = true;
      }

      this.isEmailEditable = true;
    } else {
      this.isTelephoneEditable = true;
      this.isEmailEditable = true;
      this.telephoneEditConfirmed = false;
      this.emailEditConfirmed = false;
    }

    prenomCtrl?.updateValueAndValidity({ emitEvent: false });
    nomCtrl?.updateValueAndValidity({ emitEvent: false });
    proprietaireCtrl?.updateValueAndValidity({ emitEvent: false });
  }
}
