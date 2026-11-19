import { Component, inject, OnInit, AfterViewInit, OnDestroy, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { InputTextModule } from 'primeng/inputtext';
import { InputNumberModule } from 'primeng/inputnumber';
import { ConfirmationService, MessageService } from 'primeng/api';
import { ConfirmDialogModule } from 'primeng/confirmdialog';
import { ToastModule } from 'primeng/toast';
import { DialogModule } from 'primeng/dialog';
import { TooltipModule } from 'primeng/tooltip';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { finalize } from 'rxjs/operators';
import { PaiementDevisStore } from '../store/paiement-devis.store';
import { PaymentMethod } from '../models/paiement-devis.model';
import { PageHeaderComponent } from '../../../../shared/components/page-header.component';
import { PaiementDevisService } from '../services/paiement-devis.service';
import { MoneyFormatComponent } from '../../../../shared/components/money-format.component';
import { environment } from '@/environments/environment';
import { createDevFacilitySimulation } from '../fixtures/facility-simulation.dev-fixture';
import { FacilityCommitmentPdfService } from '../services/facility-commitment-pdf.service';
import { AuthStore } from '../../../../core/auth/auth.store';

@Component({
  selector: 'app-paiement-devis-page',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    ButtonModule,
    CardModule,
    TagModule,
    InputTextModule,
    InputNumberModule,
    ConfirmDialogModule,
    ToastModule,
    DialogModule,
    TooltipModule,
    FormsModule,
    PageHeaderComponent,
    MoneyFormatComponent
  ],
  styles: [`
    .payment-page-content {
      width: 100%;
      max-width: 1200px;
      margin-inline: auto;
      display: flex;
      flex-direction: column;
      gap: 1.5rem;
    }
    .payment-final-section {
      display: grid;
      grid-template-columns: minmax(0, 1fr) minmax(0, 1fr);
      gap: 1.5rem;
      align-items: stretch;
    }
    @media (max-width: 900px) {
      .payment-final-section {
        grid-template-columns: 1fr;
      }
    }

    /* PDF Preview Dialog - Full height viewport */
    ::ng-deep .pdf-preview-dialog {
      display: flex !important;
      flex-direction: column !important;
      height: 85vh !important;
      max-height: 85vh !important;
    }

    ::ng-deep .pdf-preview-dialog .p-dialog-header {
      flex: 0 0 auto !important;
      padding: 0.875rem 1.25rem !important;
      border-bottom: 1px solid var(--onas-border-card, #e2e8f0) !important;
      background: var(--onas-bg-card, #ffffff) !important;
    }

    ::ng-deep .pdf-preview-dialog .p-dialog-content {
      flex: 1 1 auto !important;
      height: 100% !important;
      min-height: 0 !important;
      padding: 0 !important;
      margin: 0 !important;
      overflow: hidden !important;
      display: flex !important;
      flex-direction: column !important;
      background: #f8fafc !important;
    }

    :host-context(.dark) ::ng-deep .pdf-preview-dialog .p-dialog-content {
      background: #09090b !important;
    }

    ::ng-deep .pdf-preview-dialog iframe {
      width: 100% !important;
      height: 100% !important;
      flex: 1 1 auto !important;
      min-height: 0 !important;
      border: none !important;
      display: block !important;
    }
  `],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen" [dir]="isAr() ? 'rtl' : 'ltr'" [ngClass]="{'rtl': isAr()}">
      
      <!-- Page Header with Status Badge -->
      <div class="flex flex-col md:flex-row md:items-center justify-between gap-4 border-b border-slate-100 dark:border-zinc-800 pb-6">
        <app-page-header 
          [title]="'paiement.title' | translate" 
          [subtitle]="('paiement.subtitle' | translate) + ' ' + (store.context()?.numeroDemande || '') + (store.context()?.nature ? ' - ' + store.context()?.nature : '') + (store.context()?.categorie ? ' (' + store.context()?.categorie + ')' : '')" 
          class="flex-1" />
        
        @if (store.context()) {
          <div class="flex items-center gap-2">
            @if (store.isAlreadyPaid()) {
              <p-tag [value]="'paiement.status_confirmed' | translate" severity="success" [rounded]="true" styleClass="font-bold px-3 py-1.5" />
            } @else if (store.isExpired()) {
              <p-tag [value]="'paiement.status_expired' | translate" severity="danger" [rounded]="true" styleClass="font-bold px-3 py-1.5" />
            } @else if (store.context()?.currentStatus === '6') {
              <p-tag [value]="'paiement.status_in_progress' | translate" severity="warn" [rounded]="true" styleClass="font-bold px-3 py-1.5" />
            } @else if (store.context()?.currentStatus === '7') {
              <p-tag [value]="'paiement.status_pending_proof' | translate" severity="info" [rounded]="true" styleClass="font-bold px-3 py-1.5" />
            } @else {
              <p-tag [value]="'paiement.status_available' | translate" severity="info" [rounded]="true" styleClass="font-bold px-3 py-1.5" />
            }
          </div>
        }
      </div>

      <!-- Loader Global -->
      @if (store.loadingContext()) {
        <div class="flex flex-col items-center justify-center py-20 gap-4">
          <i class="pi pi-spin pi-spinner text-4xl text-[#09549e]"></i>
          <span class="text-slate-400 text-sm font-semibold">{{ 'paiement.loading' | translate }}</span>
        </div>
      } @else if (store.error()) {
        <div class="bg-rose-500/10 border border-rose-500/20 text-rose-600 dark:text-rose-400 p-6 rounded-2xl flex flex-col gap-4 text-start animate-fadein">
          <div class="flex items-start gap-4">
            <i class="pi pi-exclamation-triangle text-2xl shrink-0 mt-0.5"></i>
            <div>
              <h3 class="font-bold text-sm">{{ 'paiement.error_occurred' | translate }}</h3>
              <p class="text-xs mt-1 leading-relaxed text-slate-700 dark:text-zinc-300">{{ store.error() }}</p>
            </div>
          </div>
          <div class="flex justify-start pt-1">
            <button 
              pButton 
              type="button" 
              [label]="'paiement.back_to_tracking' | translate" 
              [icon]="isAr() ? 'pi pi-arrow-right' : 'pi pi-arrow-left'" 
              class="p-button-outlined p-button-secondary rounded-xl text-xs py-2.5 px-5 font-bold"
              (click)="onBackToTracking()">
            </button>
          </div>
        </div>
      } @else if (store.context()) {
        
        <!-- Precondition: Demand not in "Devis généré" state (Section 2) -->
        @if (isNotEligible()) {
          <div class="bg-amber-500/10 border border-amber-500/20 text-amber-800 dark:text-amber-400 p-8 rounded-2xl flex flex-col items-center justify-center gap-4 text-center animate-fadein">
            <i class="pi pi-info-circle text-4xl text-amber-500"></i>
            <div>
              <h3 class="font-bold text-base">{{ 'paiement.devis_non_disponible_title' | translate }}</h3>
              <p class="text-xs text-slate-600 dark:text-zinc-400 mt-1 max-w-md leading-relaxed">{{ 'paiement.devis_non_disponible_desc' | translate }}</p>
            </div>
            <button 
              pButton 
              type="button" 
              [label]="'paiement.back_to_tracking' | translate" 
              [icon]="isAr() ? 'pi pi-arrow-right' : 'pi pi-arrow-left'" 
              class="p-button-outlined p-button-secondary rounded-xl text-xs py-2.5 px-5 font-bold mt-2"
              (click)="onBackToTracking()">
            </button>
          </div>
        } @else {

        <!-- Already Paid View -->
        @if (store.isAlreadyPaid()) {
          <div class="bg-white dark:bg-zinc-900 border border-emerald-500/30 rounded-2xl p-8 shadow-sm flex flex-col gap-6 text-start animate-fadein max-w-2xl mx-auto">
            <div class="flex items-center gap-4 p-4 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-emerald-800 dark:text-emerald-400">
              <i class="pi pi-check-circle text-3xl text-emerald-500 shrink-0"></i>
              <div>
                <h3 class="font-black text-base">{{ 'paiement.already_paid' | translate }}</h3>
                <p class="text-xs text-slate-600 dark:text-zinc-400 mt-1 leading-relaxed">{{ 'paiement.already_paid_desc' | translate }}</p>
              </div>
            </div>

            <!-- Read-only Paid Summary Cards -->
            @if (store.context()?.paidOfflinePayment) {
              <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
                <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                  <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_ref_demande' | translate }}</span>
                  <span class="font-black text-slate-800 dark:text-white text-sm mt-1 block">{{ store.context()?.numeroDemande }}</span>
                </div>
                <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                  <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_mode' | translate }}</span>
                  <span class="font-black text-slate-800 dark:text-white text-sm mt-1 block">
                    {{ store.context()?.paidOfflinePayment?.paymentMethod === 'BankTransfer' ? (isAr() ? 'تحويل بنكي' : 'Virement bancaire') : (isAr() ? 'تحويل بريدي CCP' : 'Virement CCP') }}
                  </span>
                </div>
                <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                  <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_reference' | translate }}</span>
                  <span class="font-black text-[#09549e] font-mono text-sm mt-1 block">{{ store.context()?.paidOfflinePayment?.reference || '-' }}</span>
                </div>
                <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                  <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_montant' | translate }}</span>
                  <span class="font-black text-slate-800 dark:text-white text-sm mt-1 block">
                    {{ store.context()?.paidOfflinePayment?.amount | number:'1.3-3' }} {{ isAr() ? 'د.ت' : 'DT' }}
                  </span>
                </div>
                <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800 sm:col-span-2">
                  <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_devis' | translate }}</span>
                  <span class="font-bold text-slate-800 dark:text-white mt-1 block">
                    {{ store.context()?.paidOfflinePayment?.quoteType === 'TechnicalSupport' ? (isAr() ? 'مرافقة فنية' : 'Assistance technique') : (isAr() ? 'أشغال كاملة' : 'Travaux complets') }}
                    <span class="text-slate-400 font-normal">({{ store.context()?.paidOfflinePayment?.quoteId }})</span>
                  </span>
                </div>
              </div>
            }

            <div class="flex justify-end pt-2">
              <button 
                pButton 
                type="button" 
                [label]="'paiement.back_to_tracking' | translate" 
                [icon]="isAr() ? 'pi pi-arrow-right' : 'pi pi-arrow-left'" 
                class="p-button-outlined p-button-secondary rounded-xl text-xs py-2.5 px-5 font-bold"
                (click)="onBackToTracking()">
              </button>
            </div>
          </div>
        } @else if (store.isAwaitingProofValidation()) {
          <!-- Dedicated Pending Offline Validation State (Phase 8B) -->
          <div class="bg-white dark:bg-zinc-900 border border-slate-100 dark:border-zinc-800 rounded-2xl p-8 shadow-sm flex flex-col gap-6 text-start animate-fadein max-w-2xl mx-auto">
            <div class="flex items-center gap-4 p-4 rounded-xl bg-amber-500/10 border border-amber-500/20 text-amber-800 dark:text-amber-400">
              <i class="pi pi-clock text-3xl text-amber-500 shrink-0"></i>
              <div>
                <h3 class="font-black text-base">{{ 'paiement.proof_submitted_title' | translate }}</h3>
                <p class="text-xs text-slate-600 dark:text-zinc-400 mt-1 leading-relaxed">{{ 'paiement.proof_submitted_desc' | translate }}</p>
              </div>
            </div>

            <!-- Read-only Summary Cards -->
            <div class="grid grid-cols-1 sm:grid-cols-2 gap-4 text-xs">
              <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_ref_demande' | translate }}</span>
                <span class="font-black text-slate-800 dark:text-white text-sm mt-1 block">{{ store.context()?.numeroDemande }}</span>
              </div>
              <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_mode' | translate }}</span>
                <span class="font-black text-slate-800 dark:text-white text-sm mt-1 block">
                  {{ store.pendingOfflinePayment()?.paymentMethod === 'BankTransfer' ? (isAr() ? 'تحويل بنكي' : 'Virement bancaire') : (isAr() ? 'تحويل بريدي CCP' : 'Virement CCP') }}
                </span>
              </div>
              <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_reference' | translate }}</span>
                <span class="font-black text-[#09549e] font-mono text-sm mt-1 block">{{ store.pendingOfflinePayment()?.reference || '-' }}</span>
              </div>
              <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800">
                <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_montant' | translate }}</span>
                <span class="font-black text-slate-800 dark:text-white text-sm mt-1 block">
                  {{ store.pendingOfflinePayment()?.amount | number:'1.3-3' }} {{ isAr() ? 'د.ت' : 'DT' }}
                </span>
              </div>
              <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800 sm:col-span-2">
                <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase block">{{ 'paiement.pending_devis' | translate }}</span>
                <span class="font-bold text-slate-800 dark:text-white mt-1 block">
                  {{ store.pendingOfflinePayment()?.quoteType === 'TechnicalSupport' ? (isAr() ? 'مرافقة فنية' : 'Assistance technique') : (isAr() ? 'أشغال كاملة' : 'Travaux complets') }}
                  <span class="text-slate-400 font-normal">({{ store.pendingOfflinePayment()?.quoteId }})</span>
                </span>
              </div>
            </div>

            <div class="flex justify-end pt-2">
              <button 
                pButton 
                type="button" 
                [label]="'paiement.back_to_tracking' | translate" 
                [icon]="isAr() ? 'pi pi-arrow-right' : 'pi pi-arrow-left'" 
                class="p-button-outlined p-button-secondary rounded-xl text-xs py-2.5 px-5 font-bold"
                (click)="onBackToTracking()">
              </button>
            </div>
          </div>
        } @else {
          <!-- Expired Devis Warning (visible only when expired and NOT validated by office) -->
          @if (store.isExpired() && !store.context()?.officeValidated && !store.isAlreadyPaid()) {
            <div class="bg-amber-500/10 border border-amber-500/20 text-amber-600 dark:text-amber-400 p-6 rounded-2xl flex items-center gap-4 text-start animate-fadein">
              <i class="pi pi-clock text-2xl"></i>
              <div>
                <h3 class="font-bold text-sm">{{ 'paiement.expired_title' | translate }}</h3>
                <p class="text-xs mt-1">{{ 'paiement.expired_desc' | translate }}</p>
              </div>
            </div>
          }

          <div class="payment-page-content">
            
            <!-- SECTION 4.1: Choix de la prestation -->
            <div class="bg-white dark:bg-zinc-900 border border-slate-100 dark:border-zinc-800 rounded-2xl p-6 shadow-sm flex flex-col gap-5 text-start animate-fadein">
              <h2 class="text-sm font-black text-slate-800 dark:text-white flex items-center gap-2">
                <span class="w-7 h-7 rounded-full bg-[#09549e]/10 flex items-center justify-center text-xs text-[#09549e] font-black">1</span>
                {{ 'paiement.prestation_selection' | translate }}
              </h2>

              @if ((store.context()?.quotes?.length || 0) === 0) {
                <!-- Empty State (Section 11) -->
                <div class="py-12 px-6 flex flex-col items-center justify-center text-center bg-slate-50/50 dark:bg-zinc-850/50 border border-dashed border-slate-200 dark:border-zinc-800 rounded-2xl">
                  <div class="w-12 h-12 rounded-full bg-slate-100 dark:bg-zinc-800 flex items-center justify-center text-slate-400 dark:text-zinc-500 mb-3">
                    <i class="pi pi-inbox text-xl"></i>
                  </div>
                  <h3 class="text-sm font-bold text-slate-700 dark:text-zinc-300">
                    {{ (isAr() ? 'لا يوجد أي تقدير متاح' : 'Aucun devis disponible') }}
                  </h3>
                  <p class="text-xs text-slate-400 dark:text-zinc-500 max-w-sm mt-1">
                    {{ (isAr() ? 'لا يوجد أي تقدير متاح حالياً.' : 'Aucun devis disponible pour le moment.') }}
                  </p>
                </div>
              } @else {
                <div class="grid grid-cols-1 gap-6" 
                     [class.md:grid-cols-2]="(store.context()?.quotes?.length || 0) > 1" 
                     [class.max-w-xl]="(store.context()?.quotes?.length || 0) === 1" 
                     [class.max-w-5xl]="(store.context()?.quotes?.length || 0) > 1">
                  @for (quote of store.context()?.quotes; track quote.id) {
                    <div 
                      class="border-2 rounded-2xl p-5 cursor-pointer transition-all duration-200 flex flex-col justify-between min-h-[220px] relative animate-fadein"
                      [ngClass]="{
                        'border-[#09549e] bg-[#09549e]/5 shadow-sm': store.selectedQuoteId() === quote.id,
                        'border-slate-200 dark:border-zinc-800 hover:border-[#09549e] bg-transparent': store.selectedQuoteId() !== quote.id,
                        'opacity-60 cursor-not-allowed': !quote.selectable
                      }"
                      (click)="quote.selectable && onSelectQuote(quote.id)"
                      tabindex="0"
                      [attr.aria-selected]="store.selectedQuoteId() === quote.id"
                      (keydown.enter)="quote.selectable && onSelectQuote(quote.id)"
                      (keydown.space)="$event.preventDefault(); quote.selectable && onSelectQuote(quote.id)">
                      
                      <!-- Radio Selector / Expired Tag / Office Validated Tag -->
                      @if (quote.officeValidated) {
                        <div class="absolute top-4 right-4 sm:left-auto flex items-center gap-2" [dir]="isAr() ? 'ltr' : 'rtl'">
                          <p-tag [value]="'paiement.devis_valide_bureau' | translate" severity="info" [rounded]="true" icon="pi pi-check-circle" styleClass="text-[10px] font-bold px-2 py-0.5" />
                          <div class="w-5 h-5 rounded-full border-2 flex items-center justify-center" 
                               [class]="store.selectedQuoteId() === quote.id ? 'border-[#09549e]' : 'border-slate-300 dark:border-zinc-700'">
                            @if (store.selectedQuoteId() === quote.id) {
                              <div class="w-2.5 h-2.5 rounded-full bg-[#09549e]"></div>
                            }
                          </div>
                        </div>
                      } @else if (quote.selectable) {
                        <div class="absolute top-4 right-4 sm:left-auto" [dir]="isAr() ? 'ltr' : 'rtl'">
                          <div class="w-5 h-5 rounded-full border-2 flex items-center justify-center" 
                               [class]="store.selectedQuoteId() === quote.id ? 'border-[#09549e]' : 'border-slate-300 dark:border-zinc-700'">
                            @if (store.selectedQuoteId() === quote.id) {
                              <div class="w-2.5 h-2.5 rounded-full bg-[#09549e]"></div>
                            }
                          </div>
                        </div>
                      } @else {
                        <div class="absolute top-4 right-4 sm:left-auto" [dir]="isAr() ? 'ltr' : 'rtl'">
                          <p-tag [value]="'paiement.status_expired' | translate" severity="danger" [rounded]="true" styleClass="text-[10px] font-bold px-2 py-0.5" />
                        </div>
                      }

                    <div>
                      <div class="flex justify-between items-start mb-3 max-w-[85%]">
                        <div>
                          <h3 class="font-black text-sm text-slate-800 dark:text-white leading-tight">
                            {{ (quote.type === 'FULL_WORKS' ? 'paiement.full_works' : 'paiement.tech_support') | translate }}
                          </h3>
                          @if (quote.reference) {
                            <span class="text-[11px] font-semibold text-slate-400 dark:text-zinc-500">
                              Réf: {{ quote.reference }}
                            </span>
                          }
                        </div>
                      </div>

                      <div class="text-[11px] font-semibold text-slate-500 mb-2">
                        {{ 'paiement.responsable_travaux' | translate }}
                        <span class="text-[#09549e] font-bold">
                          {{ (quote.type === 'FULL_WORKS' ? 'paiement.resp_onas' : 'paiement.resp_client') | translate }}
                        </span>
                      </div>

                      <p class="text-xs text-slate-400 dark:text-zinc-550 mb-4 leading-relaxed font-medium">
                        {{ (quote.type === 'FULL_WORKS' ? 'paiement.full_works_desc' : 'paiement.tech_support_desc') | translate }}
                      </p>

                      <div class="text-2xl font-black text-[#09549e] mb-4">
                        <app-money-format [amount]="quote.amount" />
                      </div>
                    </div>

                    <div class="space-y-3 border-t border-slate-100 dark:border-zinc-800/80 pt-3 text-[11px] text-slate-400 dark:text-zinc-500">
                      @if (quote.expiresAt) {
                        <div class="flex justify-between">
                          <span>{{ 'paiement.expires_at' | translate }}</span>
                          <span class="font-bold text-slate-700 dark:text-zinc-300">{{ quote.expiresAt | date:'dd/MM/yyyy' }}</span>
                        </div>
                      }
                      <div class="flex justify-between items-center gap-2 pt-1">
                        <button 
                          pButton 
                          type="button" 
                          [label]="'paiement.view_pdf' | translate" 
                          icon="pi pi-eye" 
                          class="p-button-outlined p-button-secondary rounded-xl text-xs py-2 px-3 flex-1 font-bold"
                          [loading]="loadingPdfId() === quote.id && loadingPdfType() === 'VIEW'"
                          (click)="$event.stopPropagation(); viewQuotePdf(quote.id)">
                        </button>
                        <button 
                          pButton 
                          type="button" 
                          [label]="'paiement.download_pdf' | translate" 
                          icon="pi pi-download" 
                          class="p-button-outlined p-button-secondary rounded-xl text-xs py-2 px-3 flex-1 font-bold"
                          [loading]="loadingPdfId() === quote.id && loadingPdfType() === 'DOWNLOAD'"
                          (click)="$event.stopPropagation(); downloadQuotePdf(quote.id)">
                        </button>
                      </div>
                    </div>
                  </div>
                }
              </div>
            }
          </div>

            <!-- SECTION 4.2: Choix du mode de paiement -->
            @if (!store.selectedQuoteId()) {
              <div class="bg-slate-50/60 dark:bg-zinc-850 border border-dashed border-slate-200 dark:border-zinc-800 rounded-2xl p-6 flex items-center gap-4 text-start animate-fadein">
                <div class="w-10 h-10 rounded-full bg-slate-100 dark:bg-zinc-800 flex items-center justify-center text-slate-400 dark:text-zinc-500 flex-shrink-0">
                  <i class="pi pi-lock text-base"></i>
                </div>
                <div>
                  <h2 class="text-sm font-bold text-slate-500 dark:text-zinc-400 flex items-center gap-2">
                    <span class="w-6 h-6 rounded-full bg-slate-200 dark:bg-zinc-700 flex items-center justify-center text-[10px] text-slate-500 dark:text-zinc-300 font-black font-sans">2</span>
                    {{ 'paiement.payment_method' | translate }}
                  </h2>
                  <p class="text-xs text-slate-400 dark:text-zinc-500 mt-0.5">{{ 'paiement.select_quote_first' | translate }}</p>
                </div>
              </div>
            } @else if (store.selectedQuoteId() && (!store.isExpired() || store.context()?.officeValidated) && !store.isAlreadyPaid()) {
              <div class="bg-white dark:bg-zinc-900 border border-slate-100 dark:border-zinc-800 rounded-2xl p-6 shadow-sm flex flex-col gap-5 text-start animate-fadein">
                <h2 class="text-sm font-bold text-slate-800 dark:text-white flex items-center gap-2">
                  <span class="w-7 h-7 rounded-full bg-[#09549e]/10 flex items-center justify-center text-xs text-[#09549e] font-black font-sans">2</span>
                  {{ 'paiement.payment_method' | translate }}
                </h2>

                <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-4">
                  @for (method of allPaymentMethods; track method) {
                    @let isEnabled = isMethodEnabled(method);
                    <div 
                      class="border-2 rounded-2xl p-5 cursor-pointer transition-all duration-200 text-center flex flex-col items-center justify-between gap-3 min-h-[160px] relative animate-fadein"
                      [ngClass]="{
                        'border-[#09549e] bg-[#09549e]/5': store.selectedPaymentMethod() === method && isEnabled,
                        'border-slate-200 dark:border-zinc-800 hover:border-[#09549e] bg-transparent': store.selectedPaymentMethod() !== method && isEnabled,
                        'opacity-50 cursor-not-allowed bg-slate-50 dark:bg-zinc-900/50 border-dashed border-slate-200': !isEnabled
                      }"
                      (click)="isEnabled && onSelectPaymentMethod(method)"
                      tabindex="0"
                      [attr.aria-selected]="store.selectedPaymentMethod() === method"
                      (keydown.enter)="isEnabled && onSelectPaymentMethod(method)"
                      (keydown.space)="$event.preventDefault(); isEnabled && onSelectPaymentMethod(method)">
                      
                      <!-- Radio Selector -->
                      <div class="absolute top-3 right-3 sm:left-auto" [dir]="isAr() ? 'ltr' : 'rtl'">
                        <div class="w-5 h-5 rounded-full border-2 flex items-center justify-center" 
                             [class]="store.selectedPaymentMethod() === method && isEnabled ? 'border-[#09549e]' : 'border-slate-300 dark:border-zinc-700'">
                          @if (store.selectedPaymentMethod() === method && isEnabled) {
                            <div class="w-2.5 h-2.5 rounded-full bg-[#09549e]"></div>
                          }
                        </div>
                      </div>

                      <div class="w-12 h-12 rounded-2xl bg-[#09549e]/10 text-[#09549e] flex items-center justify-center mt-2 flex-shrink-0">
                        <i [class]="getMethodIcon(method) + ' text-xl'"></i>
                      </div>
                      
                      <div class="flex flex-col gap-1 w-full">
                        <span class="text-xs font-bold text-slate-800 dark:text-white">
                          {{ ('paiement.method_' + method.toLowerCase()) | translate }}
                        </span>
                        @if (!isEnabled) {
                          <span class="text-[9px] font-bold text-rose-500">
                            {{ 'paiement.indisponible' | translate }}
                          </span>
                        } @else {
                          <span class="text-[9px] text-slate-400 dark:text-zinc-500 font-medium">
                            {{ getMethodDescription(method) }}
                          </span>
                        }
                      </div>
                    </div>
                  }
                </div>
              </div>
            }

          @if (store.selectedQuoteId() && store.selectedPaymentMethod() && (!store.isExpired() || store.context()?.officeValidated) && !store.isAlreadyPaid()) {
            <div class="payment-final-section animate-fadein">
              <!-- Dynamic Details Form depending on mode -->
              <div class="bg-white dark:bg-zinc-900 border border-slate-100 dark:border-zinc-800 rounded-2xl p-6 shadow-sm flex flex-col gap-5 text-start h-full justify-between">
                <h2 class="text-sm font-black text-slate-800 dark:text-white flex items-center gap-2">
                  <span class="w-7 h-7 rounded-full bg-[#09549e]/10 flex items-center justify-center text-xs text-[#09549e] font-black font-sans">3</span>
                  {{ 'paiement.finalization' | translate }}
                </h2>

                <!-- 1. ClickToPay Web Payment -->
                @if (store.selectedPaymentMethod() === 'WEB_CLICK_TO_PAY') {
                  <div class="space-y-2">
                    <p class="text-xs text-slate-555 leading-relaxed font-medium">
                      {{ 'paiement.web_checkout_desc' | translate }}
                    </p>
                  </div>
                }

                <!-- 2. Bank/CCP Transfer Payment -->
                @if (store.selectedPaymentMethod() === 'BANK_TRANSFER' || store.selectedPaymentMethod() === 'CCP_TRANSFER') {
                  <div class="space-y-4">
                    <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800 space-y-3">
                      <h4 class="text-xs font-black text-slate-800 dark:text-white mb-2">
                        {{ (store.selectedPaymentMethod() === 'BANK_TRANSFER' ? 'paiement.bank_details_title' : 'paiement.ccp_details_title') | translate }}
                      </h4>
                      <div class="flex flex-col gap-1">
                        <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase">{{ 'paiement.beneficiary' | translate }}</span>
                        <span class="text-xs font-bold text-slate-800 dark:text-white">ONAS - Office National de l'Assainissement</span>
                      </div>
                      <div class="flex flex-col gap-1 border-t border-slate-200/50 dark:border-zinc-800/50 pt-2">
                        <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase">
                          {{ (store.selectedPaymentMethod() === 'BANK_TRANSFER' ? 'RIB' : 'CCP') | translate }}
                        </span>
                        <span class="text-xs font-mono font-black text-[#09549e] select-all tracking-wider">
                          {{ store.selectedPaymentMethod() === 'BANK_TRANSFER' ? '08 901 0001234567890 45' : '17 001 000000123456 78' }}
                        </span>
                      </div>
                      <div class="flex flex-col gap-1 border-t border-slate-200/50 dark:border-zinc-800/50 pt-2">
                        <span class="text-[10px] text-slate-400 dark:text-zinc-500 font-bold uppercase">{{ 'paiement.transfer_reference' | translate }}</span>
                        <span class="text-xs font-mono font-black text-slate-800 dark:text-white select-all">
                          {{ store.context()?.numeroDemande }}
                        </span>
                      </div>
                    </div>

                    <div class="flex flex-col gap-2">
                      <label for="proof_ref" class="text-xs font-black text-slate-800 dark:text-white">{{ 'paiement.enter_reference' | translate }}</label>
                      <input 
                        id="proof_ref" 
                        pInputText 
                        type="text" 
                        [placeholder]="'paiement.placeholder_ref' | translate"
                        class="w-full text-xs p-3 rounded-xl bg-slate-50 dark:bg-zinc-950 border border-slate-200 dark:border-zinc-800 focus:border-[#09549e]"
                        [ngModel]="store.proofReference()" 
                        (ngModelChange)="store.setProofReference($event)"
                      />
                    </div>

                    <div class="flex flex-col gap-2">
                      <label class="text-xs font-black text-slate-800 dark:text-white">{{ 'paiement.upload_proof' | translate }}</label>
                      <div class="relative border-2 border-dashed border-slate-200 dark:border-zinc-800 hover:border-[#09549e] rounded-2xl p-6 text-center cursor-pointer transition-all duration-200 bg-slate-50 dark:bg-zinc-950">
                        <input 
                          type="file" 
                          class="absolute inset-0 w-full h-full opacity-0 cursor-pointer" 
                          accept=".pdf,.png,.jpg,.jpeg"
                          (change)="onFileSelected($event, 'PROOF')"
                        />
                        <i class="pi pi-upload text-xl text-[#09549e] mb-2"></i>
                        <p class="text-xs font-bold text-slate-800 dark:text-white truncate">
                          {{ store.uploadedProof() ? store.uploadedProof()?.name : ('paiement.choose_file' | translate) }}
                        </p>
                        <p class="text-[10px] text-slate-400 dark:text-zinc-500 mt-1">PDF, PNG, JPG, JPEG (Max 5MB)</p>
                      </div>
                    </div>
                  </div>
                }

                <!-- 3. Payment Facility Module -->
                @if (store.selectedPaymentMethod() === 'FACILITY') {
                  <div class="space-y-4">
                    @if (facilityValidated()) {
                      <div class="bg-emerald-500/10 border border-emerald-500/20 text-emerald-800 dark:text-emerald-400 p-5 rounded-2xl flex items-center gap-4 text-start animate-fadein">
                        <div class="w-10 h-10 rounded-full bg-emerald-500/20 text-emerald-600 dark:text-emerald-400 flex items-center justify-center shrink-0">
                          <i class="pi pi-check text-xl"></i>
                        </div>
                        <div>
                          <h4 class="font-bold text-sm">{{ 'paiement.facility_validated_title' | translate }}</h4>
                          <p class="text-xs mt-0.5 text-slate-600 dark:text-zinc-400">{{ 'paiement.facility_validated_subtitle' | translate }}</p>
                        </div>
                      </div>
                    }

                    <div class="bg-blue-500/10 border border-blue-500/20 text-[#09549e] p-4 rounded-xl text-xs font-medium leading-relaxed font-sans">
                      {{ 'paiement.facility_welcome' | translate }}
                    </div>

                    <div class="grid grid-cols-2 gap-4">
                      <div class="flex flex-col gap-1.5">
                        <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase">{{ 'paiement.first_payment_input' | translate }}</label>
                        <input 
                          pInputText 
                          type="number"
                          step="any"
                          [ngModel]="firstPayment"
                          (ngModelChange)="onFirstPaymentChange($event)"
                          (blur)="firstPaymentTouched = true"
                          [disabled]="facilityValidated()"
                          [class.!border-rose-500]="(firstPaymentTouched || firstPayment !== null) && getFirstPaymentError()"
                          class="w-full text-xs p-2.5 rounded-xl bg-slate-50 dark:bg-zinc-950 border border-slate-200 dark:border-zinc-800 font-mono text-[#09549e] font-black"
                        />
                        @if ((firstPaymentTouched || firstPayment !== null) && getFirstPaymentError()) {
                          <span class="text-[10px] font-bold text-rose-500 leading-tight animate-fadein">
                            {{ getFirstPaymentError() }}
                          </span>
                        }
                      </div>
                      <div class="flex flex-col gap-1.5">
                        <label class="text-[10px] font-black text-slate-400 dark:text-zinc-500 uppercase">{{ 'paiement.duration_input' | translate }}</label>
                        <input 
                          pInputText 
                          type="number"
                          step="any"
                          [ngModel]="durationYears"
                          (ngModelChange)="onDurationYearsChange($event)"
                          (blur)="durationYearsTouched = true"
                          [disabled]="facilityValidated()"
                          [class.!border-rose-500]="(durationYearsTouched || durationYears !== null) && getDurationError()"
                          class="w-full text-xs p-2.5 rounded-xl bg-slate-50 dark:bg-zinc-950 border border-slate-200 dark:border-zinc-800 font-mono text-[#09549e] font-black"
                        />
                        @if ((durationYearsTouched || durationYears !== null) && getDurationError()) {
                          <span class="text-[10px] font-bold text-rose-500 leading-tight animate-fadein">
                            {{ getDurationError() }}
                          </span>
                        }
                      </div>
                    </div>

                    <button 
                      pButton 
                      type="button" 
                      [label]="'paiement.calculate' | translate" 
                      icon="pi pi-sliders-h" 
                      class="w-full p-button-secondary bg-slate-100 hover:bg-slate-200 text-slate-800 dark:bg-zinc-800 dark:hover:bg-zinc-700 dark:text-white border-0 py-2.5 rounded-xl text-xs font-bold disabled:opacity-50 disabled:cursor-not-allowed"
                      [disabled]="isCalculateDisabled()"
                      [loading]="store.calculating()"
                      (click)="onCalculateFacility()">
                    </button>

                    <!-- TODO ONAS: REMOVE FACILITY DEV SIMULATION BEFORE PRODUCTION DELIVERY -->
                    @if (isDevEnvironment) {
                      <div class="flex items-center justify-between gap-3 p-2.5 rounded-xl bg-amber-500/10 border border-dashed border-amber-500/40 text-amber-700 dark:text-amber-400">
                        <div class="flex items-center gap-2 text-xs font-semibold">
                          <span class="px-2 py-0.5 rounded text-[10px] font-black uppercase tracking-wider bg-amber-500 text-white">DEV</span>
                          <span class="text-[11px]">Simulation SIC locale (offline)</span>
                        </div>
                        <button 
                          pButton 
                          type="button" 
                          label="Simulation DEV" 
                          icon="pi pi-wrench" 
                          class="p-button-outlined p-button-warning text-xs font-bold py-1.5 px-3 rounded-lg border-amber-500/60 hover:bg-amber-500/10 disabled:opacity-40 disabled:cursor-not-allowed"
                          [disabled]="isCalculateDisabled()"
                          (click)="onDevSimulateFacility()">
                        </button>
                      </div>
                    }

                    <!-- Simulation Result Details -->
                    @if (store.simulation()) {
                      @if (store.simulation()?.valid) {
                        <div class="bg-slate-50 dark:bg-zinc-950 p-4 rounded-xl border border-slate-100 dark:border-zinc-800 space-y-2.5 text-xs text-slate-500 dark:text-zinc-400 mt-4 animate-fadein">
                          <div class="flex justify-between">
                            <span>{{ 'paiement.first_payment_input' | translate }}</span>
                            <span class="font-bold text-slate-800 dark:text-white">
                              <app-money-format [amount]="store.simulation()?.firstPaymentAmount" />
                            </span>
                          </div>
                          <div class="flex justify-between">
                            <span>{{ 'paiement.credit_amount' | translate }}</span>
                            <span class="font-bold text-slate-800 dark:text-white">
                              <app-money-format [amount]="store.simulation()?.creditAmount" />
                            </span>
                          </div>
                          <div class="flex justify-between">
                            <span>{{ 'paiement.capital_amount' | translate }}</span>
                            <span class="font-bold text-slate-800 dark:text-white">
                              <app-money-format [amount]="store.simulation()?.capitalAmount" />
                            </span>
                          </div>
                          <div class="flex justify-between">
                            <span>{{ 'paiement.interest_amount' | translate }}</span>
                            <span class="font-bold text-slate-800 dark:text-white">
                              <app-money-format [amount]="store.simulation()?.interestAmount" />
                            </span>
                          </div>
                          <div class="flex justify-between">
                            <span>{{ 'paiement.installment_count' | translate }}</span>
                            <span class="font-bold text-slate-800 dark:text-white">{{ store.simulation()?.installmentCount }}</span>
                          </div>
                          <div class="flex justify-between border-t border-dashed border-slate-200 dark:border-zinc-800 pt-2 font-black">
                            <span class="text-[#09549e] font-bold">{{ 'paiement.installment_amount' | translate }}</span>
                            <span class="text-[#09549e] text-sm font-mono">
                              <app-money-format [amount]="store.simulation()?.installmentAmount" />
                            </span>
                          </div>
                        </div>

                        <!-- Step Engagement PDF Document -->
                        <!-- Step Engagement PDF Document (Étape 4A : Génération + Consultation + Téléchargement) -->
                        <div class="border-t border-slate-100 dark:border-zinc-800 pt-4 space-y-3">
                          <h4 class="text-xs font-black text-slate-800 dark:text-white">{{ 'paiement.facility_engagement_step' | translate }}</h4>
                          
                          @if (!commitmentPdfBlob) {
                            <button 
                              pButton 
                              type="button" 
                              [label]="'paiement.generate_engagement' | translate" 
                              icon="pi pi-file-pdf" 
                              class="w-full p-button-warning py-3 rounded-xl text-xs font-bold"
                              [loading]="generatingCommitmentPdf()"
                              (click)="onGenerateCommitmentPdf()">
                            </button>
                          } @else {
                            <div class="space-y-3 animate-fadein">
                              <div class="flex items-center gap-2.5 p-3 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-emerald-700 dark:text-emerald-400 text-xs font-bold">
                                <i class="pi pi-check-circle text-emerald-600 dark:text-emerald-400 text-base"></i>
                                <span>{{ 'paiement.commitment_ready' | translate }}</span>
                              </div>
                              <div class="grid grid-cols-2 gap-3">
                                <button 
                                  pButton 
                                  type="button" 
                                  [label]="'paiement.view_commitment' | translate" 
                                  icon="pi pi-eye" 
                                  class="p-button-outlined p-button-secondary py-2.5 font-bold rounded-xl text-xs"
                                  (click)="viewCommitmentPdf()">
                                </button>
                                <button 
                                  pButton 
                                  type="button" 
                                  [label]="'paiement.download_file' | translate" 
                                  icon="pi pi-download" 
                                  class="p-button-warning py-2.5 font-bold rounded-xl text-xs"
                                  (click)="downloadCommitmentPdf()">
                                </button>
                              </div>
                            </div>
                          }
                        </div>

                        <!-- ÉTAPE 4B : Dépôt de la lettre d'engagement signée -->
                        <div class="border-t border-slate-100 dark:border-zinc-800 pt-4 space-y-3">
                          <h4 class="text-xs font-black text-slate-800 dark:text-white flex items-center gap-1.5">
                            <i class="pi pi-file-edit text-[#09549e]"></i>
                            {{ 'paiement.facility_signed_upload_step' | translate }}
                          </h4>
                          
                          <!-- Stale commitment banner -->
                          @if (store.facilityCommitment() && store.isCommitmentStale()) {
                            <div class="p-3.5 rounded-xl bg-amber-500/10 border border-amber-500/30 text-amber-800 dark:text-amber-300 text-xs font-medium space-y-1 animate-fadein">
                              <div class="flex items-start gap-2">
                                <i class="pi pi-exclamation-triangle text-amber-600 dark:text-amber-400 mt-0.5 shrink-0"></i>
                                <p>{{ 'paiement.commitment_stale_warning' | translate }}</p>
                              </div>
                            </div>
                          }

                          <!-- Valid registered commitment view -->
                          @if (store.hasValidSignedCommitment() && !replacingCommitment()) {
                            <div class="p-4 rounded-xl bg-emerald-500/10 border border-emerald-500/20 text-emerald-800 dark:text-emerald-300 space-y-3 animate-fadein">
                              <div class="flex items-center justify-between">
                                <div class="flex items-center gap-2">
                                  <i class="pi pi-check-circle text-emerald-600 dark:text-emerald-400 text-base"></i>
                                  <span class="text-xs font-bold">{{ 'paiement.signed_commitment_registered' | translate }}</span>
                                </div>
                                <span class="text-[11px] font-mono font-semibold opacity-80">{{ formatFileSize(store.facilityCommitment()?.size) }}</span>
                              </div>
                              
                              @if (store.facilityCommitment()?.fileName) {
                                <p class="text-xs font-mono font-semibold text-slate-700 dark:text-zinc-300 truncate">
                                  <i class="pi pi-file-pdf mr-1 text-rose-500"></i>{{ store.facilityCommitment()?.fileName }}
                                </p>
                              }

                              <div class="flex items-center gap-2 pt-1">
                                <button 
                                  pButton 
                                  type="button" 
                                  [label]="'paiement.view_signed_commitment' | translate" 
                                  icon="pi pi-eye" 
                                  class="p-button-outlined p-button-secondary py-2 px-3 text-xs font-bold rounded-xl flex-1"
                                  (click)="viewUploadedSignedCommitment()">
                                </button>
                                <button 
                                  pButton 
                                  type="button" 
                                  [label]="'paiement.replace_signed_commitment' | translate" 
                                  icon="pi pi-sync" 
                                  class="p-button-outlined p-button-warning py-2 px-3 text-xs font-bold rounded-xl"
                                  (click)="startReplacingCommitment()">
                                </button>
                              </div>
                            </div>
                          } @else {
                            <!-- Upload form -->
                            <div class="space-y-3 animate-fadein">
                              <p class="text-xs text-slate-500 dark:text-zinc-400 leading-relaxed font-normal">
                                {{ 'paiement.facility_signed_upload_desc' | translate }}
                              </p>

                              <div class="relative border-2 border-dashed rounded-2xl p-5 text-center cursor-pointer transition-all duration-200 bg-slate-50 dark:bg-zinc-950"
                                   [class.border-rose-400]="commitmentFileError()"
                                   [class.border-[#09549e]]="selectedCommitmentFile && !commitmentFileError()"
                                   [class.border-slate-200]="!selectedCommitmentFile && !commitmentFileError()">
                                <input 
                                  type="file" 
                                  class="absolute inset-0 w-full h-full opacity-0 cursor-pointer" 
                                  accept=".pdf,application/pdf"
                                  (change)="onCommitmentFileSelected($event)"
                                />
                                <i class="pi pi-upload text-xl text-[#09549e] mb-1.5"></i>
                                <p class="text-xs font-bold text-slate-800 dark:text-white truncate">
                                  {{ selectedCommitmentFile ? selectedCommitmentFile.name : ('paiement.choose_signed_pdf' | translate) }}
                                </p>
                                <p class="text-[10px] text-slate-400 dark:text-zinc-500 mt-1">
                                  {{ selectedCommitmentFile ? formatFileSize(selectedCommitmentFile.size) : 'PDF (Max 5 Mo)' }}
                                </p>
                              </div>

                              @if (commitmentFileError()) {
                                <div class="text-[11px] font-bold text-rose-500 flex items-center gap-1.5 animate-fadein">
                                  <i class="pi pi-times-circle"></i>
                                  <span>{{ commitmentFileError() }}</span>
                                </div>
                              }

                              <div class="flex items-center gap-2">
                                <button 
                                  pButton 
                                  type="button" 
                                  [label]="'paiement.upload_signed_commitment_btn' | translate" 
                                  icon="pi pi-upload" 
                                  class="p-button-primary bg-[#09549e] hover:bg-[#084887] border-0 py-2.5 px-4 rounded-xl text-xs font-bold flex-1"
                                  [disabled]="!selectedCommitmentFile || store.uploadingCommitment()"
                                  [loading]="store.uploadingCommitment()"
                                  (click)="uploadSignedCommitmentFile()">
                                </button>
                                
                                @if (replacingCommitment()) {
                                  <button 
                                    pButton 
                                    type="button" 
                                    [label]="'btn_annuler' | translate" 
                                    class="p-button-outlined p-button-secondary py-2.5 px-3 text-xs font-bold rounded-xl"
                                    (click)="cancelReplacingCommitment()">
                                  </button>
                                }
                              </div>
                            </div>
                          }
                        </div>
                      } @else {
                        <div class="bg-rose-500/10 border border-rose-500/20 text-rose-600 dark:text-rose-400 p-4 rounded-xl text-xs font-medium space-y-1">
                          @for (msg of store.simulation()?.validationMessages; track msg) {
                            <p>• {{ msg }}</p>
                          }
                        </div>
                      }
                    }
                  </div>
                }
              </div>

              <!-- RECAP & ACTION CARD -->
              <div class="bg-white dark:bg-zinc-900 border border-slate-100 dark:border-zinc-800 rounded-2xl p-6 shadow-sm flex flex-col gap-5 text-start h-full justify-between">
                <h3 class="text-xs font-black text-slate-400 dark:text-zinc-550 uppercase tracking-widest">
                  {{ 'paiement.recapitulatif_title' | translate }}
                </h3>

                <div class="space-y-3 text-xs">
                  <div class="flex justify-between border-b border-slate-100 dark:border-zinc-800 pb-2">
                    <span class="text-slate-400 dark:text-zinc-500 font-medium">{{ 'paiement.demande_label' | translate }}</span>
                    <span class="font-bold text-slate-800 dark:text-white">{{ store.context()?.numeroDemande }}</span>
                  </div>
                  <div class="flex justify-between border-b border-slate-100 dark:border-zinc-800 pb-2">
                    <span class="text-slate-400 dark:text-zinc-500 font-medium">{{ 'paiement.prestation_label' | translate }}</span>
                    <span class="font-bold text-slate-800 dark:text-white">
                      {{ (store.selectedQuote()?.type === 'FULL_WORKS' ? 'paiement.full_works' : 'paiement.tech_support') | translate }}
                    </span>
                  </div>
                  <div class="flex justify-between border-b border-slate-100 dark:border-zinc-800 pb-2">
                    <span class="text-slate-400 dark:text-zinc-500 font-medium">{{ 'paiement.mode_label' | translate }}</span>
                    <span class="font-bold text-[#09549e]">
                      {{ ('paiement.method_' + store.selectedPaymentMethod()?.toLowerCase()) | translate }}
                    </span>
                  </div>
                  @if (store.selectedQuote()?.expiresAt) {
                    <div class="flex justify-between border-b border-slate-100 dark:border-zinc-800 pb-2">
                      <span class="text-slate-400 dark:text-zinc-500 font-medium">{{ 'paiement.date_expiration_label' | translate }}</span>
                      <span class="font-bold text-slate-800 dark:text-white">
                        {{ store.selectedQuote()?.expiresAt | date:'dd/MM/yyyy' }}
                      </span>
                    </div>
                  }
                  <div class="flex justify-between pt-2">
                    <span class="text-slate-800 dark:text-white font-black text-sm">{{ 'paiement.total_ttc' | translate }}</span>
                    <span class="font-mono font-black text-xl text-[#09549e]">
                      <app-money-format [amount]="store.selectedQuote()?.amount" />
                    </span>
                  </div>
                </div>

                <!-- Final Dynamic Trigger Button -->
                @if (store.selectedPaymentMethod() === 'WEB_CLICK_TO_PAY') {
                  <button 
                    pButton 
                    type="button" 
                    [label]="'paiement.payer_maintenant' | translate" 
                    icon="pi pi-credit-card" 
                    class="w-full p-button-primary bg-[#09549e] hover:bg-[#084887] border-0 py-3.5 rounded-xl font-bold text-sm font-sans"
                    [loading]="store.redirecting()"
                    [disabled]="isFinalButtonDisabled()"
                    (click)="onProceedWebPayment()">
                  </button>
                }

                @if (store.selectedPaymentMethod() === 'BANK_TRANSFER' || store.selectedPaymentMethod() === 'CCP_TRANSFER') {
                  <button 
                    pButton 
                    type="button" 
                    [label]="'paiement.submit_proof' | translate" 
                    icon="pi pi-send" 
                    class="w-full p-button-primary bg-[#09549e] hover:bg-[#084887] border-0 py-3.5 rounded-xl font-bold text-sm font-sans"
                    [disabled]="isFinalButtonDisabled() || !store.canSubmitOfflinePayment()"
                    [loading]="store.uploading()"
                    (click)="onSubmitProof()">
                  </button>
                }

                @if (store.selectedPaymentMethod() === 'FACILITY') {
                  <div class="space-y-2">
                    <button 
                      pButton 
                      type="button" 
                      [label]="'paiement.validate_facility' | translate" 
                      icon="pi pi-check" 
                      class="w-full p-button-primary bg-[#09549e] hover:bg-[#084887] border-0 py-3.5 rounded-xl font-bold text-sm font-sans disabled:opacity-50 disabled:cursor-not-allowed"
                      [disabled]="isFinalButtonDisabled() || !store.hasValidSignedCommitment() || store.validatingFacility() || facilityValidated()"
                      [loading]="store.validatingFacility()"
                      (click)="onValidateFacility()">
                    </button>
                    @if (!store.hasValidSignedCommitment() && !facilityValidated()) {
                      <p class="text-[11px] text-amber-600 dark:text-amber-400 font-semibold text-center leading-tight">
                        <i class="pi pi-info-circle mr-1"></i>{{ 'paiement.validate_facility_hint_required' | translate }}
                      </p>
                    }
                  </div>
                }
              </div>
            </div>
          }
        </div>
        }
        }
      }

      <p-confirmDialog />
      
      <!-- Preview Dialog -->
      <p-dialog 
        [(visible)]="previewVisible" 
        [modal]="true" 
        [style]="{ width: 'min(90vw, 1200px)', height: '85vh', maxHeight: '85vh' }"
        [contentStyle]="{ height: 'calc(100% - 58px)', padding: '0', display: 'flex', flexDirection: 'column', flex: '1 1 auto', overflow: 'hidden' }"
        [breakpoints]="{ '960px': '94vw', '640px': '96vw' }" 
        [maximizable]="true" 
        [draggable]="false" 
        [resizable]="false"
        [appendTo]="'body'"
        (onHide)="closePreview()"
        styleClass="pdf-preview-dialog rounded-2xl overflow-hidden shadow-2xl font-sans">
        
        <ng-template pTemplate="header">
          <div class="flex items-center justify-between gap-3 w-full pr-2" [dir]="isAr() ? 'rtl' : 'ltr'">
            <div class="flex items-center gap-2.5 min-w-0">
              <div class="w-8 h-8 rounded-lg bg-rose-50 dark:bg-rose-500/10 text-rose-600 dark:text-rose-400 flex items-center justify-center shrink-0">
                <i class="pi pi-file-pdf text-base"></i>
              </div>
              <span class="text-sm sm:text-base font-bold text-slate-800 dark:text-white truncate">
                {{ ('paiement.preview_document_title' | translate) + previewName }}
              </span>
            </div>
            
            <div class="flex items-center gap-1.5 shrink-0">
              @if (rawPreviewUrl) {
                <button 
                  pButton 
                  type="button"
                  icon="pi pi-external-link" 
                  [label]="isAr() ? 'فتح في نافذة جديدة' : 'Ouvrir'"
                  class="p-button-outlined p-button-sm p-button-secondary rounded-xl text-xs font-semibold h-8 hidden sm:inline-flex"
                  [pTooltip]="isAr() ? 'فتح في نافذة جديدة' : 'Ouvrir dans un nouvel onglet'"
                  tooltipPosition="bottom"
                  (click)="openExternally()">
                </button>
                <button 
                  pButton 
                  type="button"
                  icon="pi pi-external-link" 
                  class="p-button-text p-button-secondary p-button-rounded w-8 h-8 sm:hidden"
                  [pTooltip]="isAr() ? 'فتح في نافذة جديدة' : 'Ouvrir dans un nouvel onglet'"
                  tooltipPosition="bottom"
                  (click)="openExternally()">
                </button>
              }
            </div>
          </div>
        </ng-template>

        @if (loadingPreview()) {
          <div class="flex-1 w-full h-full flex flex-col justify-center items-center gap-3 bg-slate-50 dark:bg-zinc-950 p-8">
            <i class="pi pi-spin pi-spinner text-4xl text-[#09549e]"></i>
            <span class="text-xs font-semibold text-slate-500 dark:text-zinc-400">
              {{ isAr() ? 'جاري تحميل الوثيقة...' : 'Chargement du document en cours...' }}
            </span>
          </div>
        } @else {
          <div class="flex-1 w-full h-full flex flex-col min-h-0 bg-slate-100 dark:bg-zinc-950 p-1 sm:p-2" [dir]="isAr() ? 'rtl' : 'ltr'">
            @if (previewType === 'pdf' && previewUrl) {
              <iframe 
                [src]="previewUrl" 
                class="w-full h-full flex-1 min-h-0 border-0 rounded-lg shadow-sm bg-white"
                [title]="'paiement.preview_pdf_title' | translate">
              </iframe>
            } @else if (previewType === 'image' && previewUrl) {
              <div class="w-full h-full flex-1 min-h-0 flex items-center justify-center overflow-auto p-4 bg-zinc-900/5 dark:bg-black/40 rounded-xl border border-dashed border-slate-200 dark:border-zinc-800">
                <img 
                  [src]="previewUrl" 
                  class="max-w-full max-h-full object-contain rounded-lg shadow-md"
                  [alt]="'paiement.preview_doc_alt' | translate" />
              </div>
            } @else {
              <div class="w-full h-full flex-1 flex flex-col items-center justify-center gap-4 text-center p-8 bg-white dark:bg-zinc-900 rounded-xl shadow-sm border border-slate-200 dark:border-zinc-800">
                <div class="w-16 h-16 rounded-full bg-amber-50 dark:bg-amber-950/20 text-amber-500 flex items-center justify-center">
                  <i class="pi pi-exclamation-triangle text-3xl"></i>
                </div>
                <div class="flex flex-col gap-1 max-w-md">
                  <span class="text-base font-bold text-slate-800 dark:text-white">{{ 'paiement.preview_unavailable' | translate }}</span>
                  <span class="text-sm text-slate-500 font-medium">
                    {{ 'paiement.preview_unavailable_desc' | translate }}
                  </span>
                </div>
                <button 
                  pButton 
                  icon="pi pi-download" 
                  [label]="'paiement.download_file' | translate" 
                  class="p-button-primary rounded-xl font-bold mt-2"
                  (click)="downloadDirectlyFromPreview()">
                </button>
              </div>
            }
          </div>
        }
      </p-dialog>
    </div>
  `
})
export class PaiementDevisPageComponent implements OnInit, AfterViewInit, OnDestroy {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  public store = inject(PaiementDevisStore);
  private translate = inject(TranslateService);
  private confirmService = inject(ConfirmationService);
  private toastService = inject(MessageService);
  private devisService = inject(PaiementDevisService);
  private sanitizer = inject(DomSanitizer);
  private commitmentPdfService = inject(FacilityCommitmentPdfService);
  private authStore = inject(AuthStore);

  demandeId: string = '';
  
  // Facility Form Inputs
  firstPayment: number | null = 0;
  durationYears: number | null = 1;
  firstPaymentTouched: boolean = false;
  durationYearsTouched: boolean = false;
  private isProgrammaticUpdate: boolean = false;

  // Commitment PDF State (Étape 4A)
  commitmentPdfBlob: Blob | null = null;
  commitmentPdfUrl: string | null = null;
  commitmentPdfSafeUrl: SafeResourceUrl | null = null;
  generatingCommitmentPdf = signal<boolean>(false);
  previewContext: 'QUOTE' | 'COMMITMENT' = 'QUOTE';

  // Signed Commitment Upload State (Étape 4B)
  selectedCommitmentFile: File | null = null;
  commitmentFileError = signal<string | null>(null);
  replacingCommitment = signal<boolean>(false);
  facilityValidated = signal<boolean>(false);

  // TODO ONAS: REMOVE FACILITY DEV SIMULATION BEFORE PRODUCTION DELIVERY
  readonly isDevEnvironment = !environment.production;

  // Custom properties for secure document preview/download
  allPaymentMethods: PaymentMethod[] = ['WEB_CLICK_TO_PAY', 'BANK_TRANSFER', 'CCP_TRANSFER', 'FACILITY'];
  loadingPdfId = signal<string | null>(null);
  loadingPdfType = signal<'VIEW' | 'DOWNLOAD' | null>(null);

  protected previewVisible = false;
  protected previewName = '';
  protected previewType: 'pdf' | 'image' | 'unsupported' = 'pdf';
  protected previewUrl: SafeResourceUrl | null = null;
  protected rawPreviewUrl: string | null = null;
  protected loadingPreview = signal(false);

  ngOnInit() {
    this.route.paramMap.subscribe(params => {
      this.demandeId = params.get('demandeId') || '';
      if (this.demandeId) {
        this.store.reset();
        this.store.loadContext(this.demandeId);
      }
    });
  }

  ngAfterViewInit() {
    this.clearStaleOverlayScrollLock();
  }

  ngOnDestroy() {
    this.clearCommitmentPdf();
  }

  clearCommitmentPdf(): void {
    if (this.commitmentPdfUrl) {
      window.URL.revokeObjectURL(this.commitmentPdfUrl);
      this.commitmentPdfUrl = null;
    }
    this.commitmentPdfSafeUrl = null;
    this.commitmentPdfBlob = null;
  }

  private clearStaleOverlayScrollLock() {
    requestAnimationFrame(() => {
      const activeModals = document.querySelectorAll('.p-dialog, p-dialog, .p-confirmdialog, p-confirmdialog');
      let hasVisibleModal = false;
      activeModals.forEach(modal => {
        const rect = modal.getBoundingClientRect();
        if (rect.width > 0 && rect.height > 0) {
          hasVisibleModal = true;
        }
      });

      if (!hasVisibleModal) {
        document.body.classList.remove('p-overflow-hidden');
        document.body.style.removeProperty('overflow');
        document.documentElement.style.removeProperty('overflow');
      }

      window.scrollTo({ top: 0, behavior: 'auto' });
    });
  }

  isAr(): boolean {
    return this.translate.currentLang === 'ar';
  }

  onSelectQuote(quoteId: string) {
    this.store.selectQuote(quoteId);
    this.clearCommitmentPdf();
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
    this.replacingCommitment.set(false);
    this.firstPayment = 0;
    this.durationYears = 1;
    this.firstPaymentTouched = false;
    this.durationYearsTouched = false;
  }

  onSelectPaymentMethod(method: any) {
    this.store.selectPaymentMethod(method as PaymentMethod);
  }

  getMethodIcon(method: PaymentMethod): string {
    switch (method) {
      case 'WEB_CLICK_TO_PAY': return 'pi pi-credit-card';
      case 'BANK_TRANSFER': return 'pi pi-building';
      case 'CCP_TRANSFER': return 'pi pi-envelope';
      case 'FACILITY': return 'pi pi-percentage';
      default: return 'pi pi-money-bill';
    }
  }

  isMethodEnabled(method: PaymentMethod): boolean {
    const ctx = this.store.context();
    return ctx?.allowedPaymentMethods?.includes(method) ?? false;
  }

  getMethodDescription(method: PaymentMethod): string {
    const isAr = this.isAr();
    switch (method) {
      case 'WEB_CLICK_TO_PAY': return isAr ? 'الدفع الإلكتروني المؤمن' : 'Paiement en ligne sécurisé';
      case 'BANK_TRANSFER': return isAr ? 'تحويل بنكي مباشر' : 'Virement bancaire direct';
      case 'CCP_TRANSFER': return isAr ? 'تحويل بريدي CCP' : 'Virement de compte CCP';
      case 'FACILITY': return isAr ? 'تقسيط المبالغ المستحقة' : 'Échelonnement en versements';
      default: return '';
    }
  }

  formatAmount(amount?: number): string {
    if (amount === undefined || amount === null) return '0,000';
    const fixed = amount.toFixed(3);
    const parts = fixed.split('.');
    parts[0] = parts[0].replace(/\B(?=(\d{3})+(?!\d))/g, ' ');
    return parts[0] + ',' + parts[1];
  }

  isFinalButtonDisabled(): boolean {
    return !this.store.selectedQuoteId() || 
           !this.store.selectedPaymentMethod() || 
           this.store.isExpired() || 
           this.store.isAlreadyPaid() || 
           this.store.redirecting() || 
           this.store.uploading() || 
           this.store.uploadingCommitment() ||
           this.store.submitting();
  }

  // Secure Consultation logic (returns Blob, opens in existing Portal previewer)
  viewQuotePdf(quoteId: string) {
    this.loadingPdfId.set(quoteId);
    this.loadingPdfType.set('VIEW');
    this.previewContext = 'QUOTE';
    this.previewType = 'pdf';
    this.previewVisible = true;
    this.loadingPreview.set(true);

    const quote = this.store.context()?.quotes.find(q => q.id === quoteId);
    if (quote) {
      const translationKey = quote.type === 'FULL_WORKS' ? 'paiement.preview_full_works' : 'paiement.preview_tech_support';
      this.translate.get(translationKey).subscribe(val => this.previewName = val);
    } else {
      this.translate.get('paiement.preview_default').subscribe(val => this.previewName = val);
    }

    this.devisService.getQuoteDocument(this.demandeId, quoteId, false)
      .pipe(finalize(() => {
        this.loadingPreview.set(false);
        this.loadingPdfId.set(null);
        this.loadingPdfType.set(null);
      }))
      .subscribe({
        next: (blob) => {
          if (blob && blob.size > 0) {
            this.rawPreviewUrl = window.URL.createObjectURL(blob);
            this.previewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPreviewUrl);
          } else {
            this.showQuoteError('EMPTY_BLOB');
          }
        },
        error: (err) => this.handleQuoteHttpError(err)
      });
  }

  // Secure Download logic (returns Blob, downloads locally using an <a> tag)
  downloadQuotePdf(quoteId: string) {
    this.loadingPdfId.set(quoteId);
    this.loadingPdfType.set('DOWNLOAD');

    const numDemande = this.store.context()?.numeroDemande || this.demandeId;
    const rawFileName = 'Devis_Branchement_' + numDemande + '_' + quoteId + '.pdf';
    const cleanFileName = rawFileName.replace(/[/\\?%*:|"<>]/g, '_');

    this.devisService.getQuoteDocument(this.demandeId, quoteId, true)
      .pipe(finalize(() => {
        this.loadingPdfId.set(null);
        this.loadingPdfType.set(null);
      }))
      .subscribe({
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
  }

  // Commitment PDF consultation (Étape 4A : ouvre dans le visualiseur intégré)
  viewCommitmentPdf() {
    if (!this.commitmentPdfBlob || !this.commitmentPdfUrl) return;

    this.previewContext = 'COMMITMENT';
    this.previewType = 'pdf';
    this.translate.get('paiement.preview_commitment').subscribe(val => this.previewName = val);
    this.rawPreviewUrl = this.commitmentPdfUrl;
    this.previewUrl = this.commitmentPdfSafeUrl;
    this.previewVisible = true;
    this.loadingPreview.set(false);
  }

  // Commitment PDF download (Étape 4A : télécharge le même Blob généré)
  downloadCommitmentPdf() {
    if (!this.commitmentPdfBlob) return;

    const numDemande = this.store.context()?.numeroDemande || this.demandeId;
    const cleanFileName = this.commitmentPdfService.getCommitmentFileName(numDemande);

    const url = window.URL.createObjectURL(this.commitmentPdfBlob);
    const a = document.createElement('a');
    a.href = url;
    a.download = cleanFileName;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    window.URL.revokeObjectURL(url);
  }

  protected closePreview() {
    this.previewVisible = false;
    this.previewUrl = null;
    if (this.rawPreviewUrl) {
      if (this.rawPreviewUrl !== this.commitmentPdfUrl) {
        window.URL.revokeObjectURL(this.rawPreviewUrl);
      }
      this.rawPreviewUrl = null;
    }
    this.previewName = '';
    this.loadingPreview.set(false);
  }

  protected openExternally() {
    if (this.rawPreviewUrl) {
      window.open(this.rawPreviewUrl, '_blank');
    }
  }

  protected downloadDirectlyFromPreview() {
    if (this.previewContext === 'COMMITMENT') {
      if (this.commitmentPdfBlob) {
        this.downloadCommitmentPdf();
      } else {
        const quote = this.store.selectedQuote();
        if (quote) {
          this.downloadUploadedCommitmentPdf(quote.id);
        }
      }
    } else {
      const quote = this.store.selectedQuote();
      if (quote) {
        this.downloadQuotePdf(quote.id);
      }
    }
  }

  private handleQuoteHttpError(err: any) {
    this.closePreview();
    let detailKey = 'paiement.error_occurred';
    
    if (err && err.status) {
      switch (err.status) {
        case 401:
          detailKey = 'auth.session_expired';
          break;
        case 403:
          detailKey = 'suivi_branchement.devis_non_autorise';
          break;
        case 404:
          detailKey = 'suivi_branchement.devis_non_trouve';
          break;
        case 409:
          detailKey = 'suivi_branchement.devis_version_obsolete';
          break;
      }
    }

    this.translate.get(detailKey).subscribe(detail => {
      const finalDetail = detail === detailKey
        ? (this.isAr() ? 'حدث خطأ أثناء تحميل الملف. يرجى المحاولة مرة أخرى.' : 'Une erreur est survenue lors du chargement du fichier. Veuillez réessayer.')
        : detail;

      this.toastService.add({
        severity: 'error',
        summary: this.isAr() ? 'خطأ' : 'Erreur',
        detail: finalDetail
      });
    });
  }

  private showQuoteError(code: string) {
    this.closePreview();
    const detailKey = code === 'NO_QUOTE' ? 'suivi_branchement.devis_non_disponible' : 'suivi_branchement.devis_document_vide';
    this.translate.get(detailKey).subscribe(detail => {
      const finalDetail = detail === detailKey
        ? (this.isAr() ? 'مستند عرض السعر فارغ.' : 'Le document du devis est vide.')
        : detail;

      this.toastService.add({
        severity: 'error',
        summary: this.isAr() ? 'خطأ' : 'Erreur',
        detail: finalDetail
      });
    });
  }

  onFileSelected(event: any, type: 'PROOF' | 'COMMITMENT') {
    const fileList: FileList = event.target.files;
    if (fileList.length > 0) {
      const file = fileList[0];
      if (type === 'PROOF') {
        this.store.setUploadedProof(file);
      } else {
        this.store.setUploadedCommitment(file);
      }
    }
  }

  onFirstPaymentChange(val: any) {
    this.firstPayment = (val === '' || val === null || val === undefined) ? null : Number(val);
    this.clearCommitmentPdf();
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
    this.replacingCommitment.set(false);
    if (!this.isProgrammaticUpdate) {
      this.store.invalidateFacilitySimulation();
    }
  }

  onDurationYearsChange(val: any) {
    this.durationYears = (val === '' || val === null || val === undefined) ? null : Number(val);
    this.clearCommitmentPdf();
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
    this.replacingCommitment.set(false);
    if (!this.isProgrammaticUpdate) {
      this.store.invalidateFacilitySimulation();
    }
  }

  getFirstPaymentError(): string | null {
    if (this.firstPayment === null || this.firstPayment === undefined || isNaN(this.firstPayment)) {
      return this.translate.instant('paiement.first_payment_required');
    }
    if (this.firstPayment < 0) {
      return this.translate.instant('paiement.first_payment_negative');
    }
    const quote = this.store.selectedQuote();
    if (quote && this.firstPayment > quote.amount) {
      return this.translate.instant('paiement.first_payment_exceeds_quote');
    }
    return null;
  }

  getDurationError(): string | null {
    if (this.durationYears === null || this.durationYears === undefined || isNaN(this.durationYears)) {
      return this.translate.instant('paiement.duration_required');
    }
    if (!Number.isInteger(this.durationYears)) {
      return this.translate.instant('paiement.duration_must_be_integer');
    }
    if (this.durationYears < 1 || this.durationYears > 8) {
      return this.translate.instant('paiement.duration_range');
    }
    return null;
  }

  isCalculateDisabled(): boolean {
    return this.facilityValidated() ||
           this.store.calculating() || 
           this.getFirstPaymentError() !== null || 
           this.getDurationError() !== null;
  }

  onCalculateFacility() {
    this.firstPaymentTouched = true;
    this.durationYearsTouched = true;
    if (this.isCalculateDisabled()) {
      return;
    }
    if (this.firstPayment === null || this.durationYears === null) {
      return;
    }
    this.clearCommitmentPdf();
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
    this.replacingCommitment.set(false);
    this.store.simulateFacility(
      this.firstPayment,
      this.durationYears,
      (sim) => {
        this.isProgrammaticUpdate = true;
        if (sim.firstPaymentAmount !== undefined && sim.firstPaymentAmount !== null) {
          this.firstPayment = sim.firstPaymentAmount;
        }
        if (sim.durationYears !== undefined && sim.durationYears !== null) {
          this.durationYears = sim.durationYears;
        }
        this.isProgrammaticUpdate = false;
      },
      (error) => {
        this.toastService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ في المحاكاة' : 'Erreur de simulation',
          detail: error || (this.isAr() ? 'تعذر حساب المحاكاة عبر منظومة ONAS' : 'Impossible de calculer la simulation via le système ONAS'),
          life: 5000
        });
      }
    );
  }

  // TODO ONAS: REMOVE FACILITY DEV SIMULATION BEFORE PRODUCTION DELIVERY
  onDevSimulateFacility() {
    this.firstPaymentTouched = true;
    this.durationYearsTouched = true;
    if (this.isCalculateDisabled()) {
      return;
    }
    const quote = this.store.selectedQuote();
    if (!quote || this.firstPayment === null || this.durationYears === null) {
      return;
    }

    this.clearCommitmentPdf();
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
    this.replacingCommitment.set(false);
    const devSimulation = createDevFacilitySimulation(
      quote.amount,
      this.firstPayment,
      this.durationYears
    );

    this.store.applyDevFacilitySimulation(devSimulation);

    this.toastService.add({
      severity: 'info',
      summary: 'Simulation DEV (Fixture)',
      detail: 'Données de simulation factices chargées (SIC offline).',
      life: 3000
    });
  }

  async onGenerateCommitmentPdf() {
    const sim = this.store.simulation();
    if (!sim || !sim.valid) return;

    const ctx = this.store.context();
    const quote = this.store.selectedQuote();

    // CRITICAL: Owner identity comes exclusively from Branchement (ctx), NEVER authStore.user()
    const ownerFullName = (ctx?.ownerName || (ctx?.ownerFirstName && ctx?.ownerLastName ? `${ctx.ownerFirstName} ${ctx.ownerLastName}` : '')).trim();
    const ownerAddress = (ctx?.ownerAddress || ctx?.propertyAddress || '').trim();
    const propertyAddress = (ctx?.propertyAddress || '').trim();

    this.generatingCommitmentPdf.set(true);

    try {
      const blob = await this.commitmentPdfService.generateCommitmentPdf({
        numeroDemande: ctx?.numeroDemande || this.demandeId,
        quoteId: quote?.id,
        quoteReference: quote?.reference,
        ownerName: ownerFullName,
        ownerCin: ctx?.ownerCin,
        ownerAddress: ownerAddress,
        propertyAddress: propertyAddress,
        sonedeReference: ctx?.sonedeReference,
        district: ctx?.district,
        directionRegionale: ctx?.directionRegionale,
        dateDemande: ctx?.dateDemande,
        simulation: sim
      });

      this.clearCommitmentPdf();
      this.commitmentPdfBlob = blob;
      this.commitmentPdfUrl = window.URL.createObjectURL(blob);
      this.commitmentPdfSafeUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.commitmentPdfUrl);

      this.translate.get([
        'paiement.facility_gen_success_summary',
        'paiement.facility_gen_success_detail'
      ]).subscribe(res => {
        this.toastService.add({
          severity: 'success',
          summary: res['paiement.facility_gen_success_summary'],
          detail: res['paiement.facility_gen_success_detail'],
          life: 4000
        });
      });
    } catch (err) {
      this.clearCommitmentPdf();
      this.toastService.add({
        severity: 'error',
        summary: this.isAr() ? 'خطأ' : 'Erreur',
        detail: this.isAr()
          ? 'تعذر إنشاء مطبوعة الالتزام. يرجى المحاولة مرة أخرى.'
          : 'Impossible de générer la lettre d\'engagement. Veuillez réessayer.',
        life: 5000
      });
    } finally {
      this.generatingCommitmentPdf.set(false);
    }
  }

  // Étape 4B : Signed Commitment Methods
  formatFileSize(bytes?: number): string {
    if (!bytes || bytes <= 0) return '0 Ko';
    if (bytes < 1024 * 1024) {
      return `${(bytes / 1024).toFixed(0)} Ko`;
    }
    return `${(bytes / (1024 * 1024)).toFixed(2)} Mo`;
  }

  onCommitmentFileSelected(event: any) {
    const fileList: FileList = event.target.files;
    this.commitmentFileError.set(null);
    if (!fileList || fileList.length === 0) {
      this.selectedCommitmentFile = null;
      return;
    }
    const file = fileList[0];
    const extension = file.name?.split('.').pop()?.toLowerCase();
    if (extension !== 'pdf') {
      this.selectedCommitmentFile = null;
      this.commitmentFileError.set(this.translate.instant('paiement.err_pdf_only'));
      return;
    }
    if (file.size > 5 * 1024 * 1024) {
      this.selectedCommitmentFile = null;
      this.commitmentFileError.set(this.translate.instant('paiement.err_file_size_5mb'));
      return;
    }
    this.selectedCommitmentFile = file;
  }

  uploadSignedCommitmentFile() {
    if (!this.selectedCommitmentFile) return;
    this.commitmentFileError.set(null);
    this.store.uploadSignedCommitmentByQuote(
      this.selectedCommitmentFile,
      (commitment) => {
        this.selectedCommitmentFile = null;
        this.replacingCommitment.set(false);
        this.toastService.add({
          severity: 'success',
          summary: this.translate.instant('paiement.facility_upload_success_summary'),
          detail: this.translate.instant('paiement.facility_upload_success_detail'),
          life: 4000
        });
      },
      (errorMsg) => {
        this.commitmentFileError.set(errorMsg);
      }
    );
  }

  startReplacingCommitment() {
    this.replacingCommitment.set(true);
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
  }

  cancelReplacingCommitment() {
    this.replacingCommitment.set(false);
    this.selectedCommitmentFile = null;
    this.commitmentFileError.set(null);
  }

  viewUploadedSignedCommitment() {
    const quote = this.store.selectedQuote();
    if (!quote) return;

    this.previewContext = 'COMMITMENT';
    this.previewType = 'pdf';
    this.translate.get('paiement.preview_commitment').subscribe(val => this.previewName = val);
    this.previewVisible = true;
    this.loadingPreview.set(true);

    this.devisService.getFacilityCommitmentDocumentByQuote(quote.id, false)
      .pipe(finalize(() => {
        this.loadingPreview.set(false);
      }))
      .subscribe({
        next: (blob) => {
          if (blob && blob.size > 0) {
            this.rawPreviewUrl = window.URL.createObjectURL(blob);
            this.previewUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPreviewUrl);
          } else {
            this.showQuoteError('EMPTY_BLOB');
          }
        },
        error: (err) => this.handleQuoteHttpError(err)
      });
  }

  downloadUploadedCommitmentPdf(quoteId: string) {
    const numDemande = this.store.context()?.numeroDemande || this.demandeId;
    const cleanFileName = `Engagement_Signe_${numDemande}.pdf`;

    this.devisService.getFacilityCommitmentDocumentByQuote(quoteId, true)
      .subscribe({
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
          }
        },
        error: (err) => this.handleQuoteHttpError(err)
      });
  }

  onValidateFacility() {
    if (!this.store.hasValidSignedCommitment() || this.store.validatingFacility() || this.facilityValidated()) {
      return;
    }

    this.store.validateFacility(
      (res) => {
        this.facilityValidated.set(true);
        this.translate.get([
          'paiement.facility_validation_success_summary',
          'paiement.facility_validation_success_detail'
        ]).subscribe(resTrans => {
          this.toastService.add({
            severity: 'success',
            summary: resTrans['paiement.facility_validation_success_summary'] || (this.isAr() ? 'تأكيد التسهيلات' : 'Validation réussie'),
            detail: resTrans['paiement.facility_validation_success_detail'] || (this.isAr() ? 'تم تأكيد وتفعيل تسهيلات الدفع بنجاح.' : 'Votre facilité de paiement a été validée avec succès.'),
            life: 4000
          });
        });
        setTimeout(() => {
          this.onBackToTracking();
        }, 2000);
      },
      (errorMsg) => {
        this.toastService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ' : 'Erreur',
          detail: errorMsg || (this.isAr() ? 'تعذر تأكيد تسهيلات الدفع.' : 'Impossible de valider la facilité de paiement.'),
          life: 5000
        });
      }
    );
  }

  onSubmitCommitment() {
    this.onValidateFacility();
  }

  onSubmitProof() {
    this.store.uploadPaymentProof(() => {
      this.translate.get([
        'paiement.proof_submit_success_summary',
        'paiement.proof_submit_success_detail'
      ]).subscribe(res => {
        this.toastService.add({
          severity: 'success',
          summary: res['paiement.proof_submit_success_summary'],
          detail: res['paiement.proof_submit_success_detail'],
          life: 4000
        });
      });
      setTimeout(() => {
        this.router.navigate(['/branchement/suivi']);
      }, 2000);
    });
  }

  onProceedWebPayment() {
    this.translate.get([
      'paiement.confirm_web_msg',
      'paiement.confirm_web_header',
      'paiement.confirm_web_accept',
      'paiement.confirm_web_reject'
    ]).subscribe(res => {
      this.confirmService.confirm({
        message: res['paiement.confirm_web_msg'],
        header: res['paiement.confirm_web_header'],
        icon: 'pi pi-credit-card',
        acceptLabel: res['paiement.confirm_web_accept'],
        rejectLabel: res['paiement.confirm_web_reject'],
        accept: () => {
          this.store.initializeWebPayment();
        }
      });
    });
  }

  isNotEligible(): boolean {
    const status = this.store.context()?.quoteStatus;
    return status === 'NOT_ELIGIBLE' || status === 'AWAITING_ADMIN_VALIDATION';
  }

  goBackToTracking(): void {
    this.onBackToTracking();
  }

  onBackToTracking(): void {
    if (this.demandeId) {
      this.router.navigate(['/branchement/suivi'], { queryParams: { id: this.demandeId } });
    } else {
      this.router.navigate(['/branchement/suivi']);
    }
  }
}
