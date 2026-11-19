import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TranslateModule, TranslateService } from '@ngx-translate/core';

@Component({
  selector: 'app-payment-failure',
  standalone: true,
  imports: [CommonModule, ButtonModule, CardModule, TranslateModule],
  template: `
    <div class="flex items-center justify-center min-h-screen bg-onas-bg p-6" [dir]="isAr() ? 'rtl' : 'ltr'">
      <p-card styleClass="w-full max-w-lg bg-onas-bg-card border border-onas-border-card shadow-2xl p-6 rounded-2xl text-center">
        <div class="mb-6">
          <div class="inline-flex items-center justify-center w-20 h-20 rounded-full bg-rose-500/10 text-rose-500">
            <i class="pi pi-exclamation-circle text-5xl"></i>
          </div>
        </div>

        <h1 class="text-2xl font-black text-onas-text-title">
          {{ 'paiement.failure_title' | translate }}
        </h1>
        
        <p class="text-onas-text-muted mt-2 font-medium">
          {{ 'paiement.failure_subtitle' | translate }}
        </p>

        @if (errorMessage()) {
          <div class="bg-rose-500/10 border border-rose-500/20 text-rose-600 dark:text-rose-400 rounded-xl p-4 my-6 text-sm font-medium">
            {{ errorMessage() }}
          </div>
        }

        <div class="bg-onas-bg/60 rounded-xl p-5 border border-onas-border-card my-6 space-y-3 text-sm text-start">
          <div class="flex justify-between">
            <span class="text-onas-text-muted">{{ 'paiement.tx_id' | translate }}</span>
            <span class="font-mono text-onas-text-title font-bold">{{ paymentId() }}</span>
          </div>
          <div class="flex justify-between">
            <span class="text-onas-text-muted">{{ 'paiement.ext_tx_id' | translate }}</span>
            <span class="font-mono text-onas-text-title font-bold">{{ extTxId() }}</span>
          </div>
        </div>

        <div class="flex flex-col gap-3">
          <button 
            pButton 
            type="button" 
            [label]="'paiement.back_to_tracking' | translate" 
            icon="pi pi-arrow-left"
            class="w-full p-button-secondary p-3 rounded-xl font-bold"
            (click)="goBack()">
          </button>
        </div>
      </p-card>
    </div>
  `
})
export class PaymentFailureComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private router = inject(Router);
  private translate = inject(TranslateService);

  paymentId = signal<string>('');
  extTxId = signal<string>('');
  errorMessage = signal<string>('');

  ngOnInit() {
    this.route.queryParams.subscribe(params => {
      this.paymentId.set(params['paymentId'] || '');
      this.extTxId.set(params['extTxId'] || '');
      this.errorMessage.set(params['message'] || '');
    });
  }

  isAr(): boolean {
    return this.translate.currentLang === 'ar';
  }

  goBack() {
    this.router.navigate(['/branchement/suivi']);
  }
}
