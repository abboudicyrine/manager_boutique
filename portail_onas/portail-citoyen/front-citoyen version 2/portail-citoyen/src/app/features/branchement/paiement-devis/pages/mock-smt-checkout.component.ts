import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, Router } from '@angular/router';
import { HttpClient } from '@angular/common/http';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { environment } from '@/environments/environment';

@Component({
  selector: 'app-mock-smt-checkout',
  standalone: true,
  imports: [CommonModule, ButtonModule, CardModule],
  template: `
    <div class="flex items-center justify-center min-h-screen bg-slate-900 text-slate-100 p-6">
      <p-card styleClass="w-full max-w-lg bg-slate-800 border border-slate-700 shadow-2xl p-6 rounded-2xl">
        <div class="text-center mb-8">
          <div class="inline-flex items-center justify-center w-16 h-16 rounded-2xl bg-cyan-500/10 text-cyan-400 mb-4">
            <i class="pi pi-credit-card text-3xl"></i>
          </div>
          <h1 class="text-2xl font-black tracking-tight text-white">SIMULATEUR CLICKTOPAY (SMT)</h1>
          <p class="text-slate-400 text-sm mt-1">Environnement de test local ONAS</p>
        </div>

        <div class="bg-slate-900/60 rounded-xl p-5 border border-slate-700/50 mb-8 space-y-3 text-sm">
          <div class="flex justify-between">
            <span class="text-slate-400">Référence Demande</span>
            <span class="font-mono text-white font-bold">{{ numeroDemande() }}</span>
          </div>
          <div class="flex justify-between">
            <span class="text-slate-400">ID de Transaction Interne</span>
            <span class="font-mono text-slate-300">{{ paymentId() }}</span>
          </div>
          <div class="flex justify-between">
            <span class="text-slate-400">ID de Transaction Externe</span>
            <span class="font-mono text-slate-300">{{ extTxId() }}</span>
          </div>
          <div class="border-t border-slate-700/50 my-2 pt-2 flex justify-between items-center">
            <span class="text-slate-400 font-bold">Montant à payer</span>
            <span class="text-xl font-black text-cyan-400">{{ amount() }} TND</span>
          </div>
        </div>

        <div class="space-y-4">
          <button 
            pButton 
            type="button" 
            label="Simuler Paiement Réussi (SUCCESS)" 
            icon="pi pi-check-circle"
            class="w-full p-button-success p-3 text-base rounded-xl font-bold"
            (click)="onComplete('SUCCESS')"
            [disabled]="loading()">
          </button>
          
          <button 
            pButton 
            type="button" 
            label="Simuler Paiement Rejeté (REJECTED)" 
            icon="pi pi-times-circle"
            class="w-full p-button-danger p-3 text-base rounded-xl font-bold"
            (click)="onComplete('REJECTED')"
            [disabled]="loading()">
          </button>

          <button 
            pButton 
            type="button" 
            label="Simuler Annulation (CANCELLED)" 
            icon="pi pi-info-circle"
            class="w-full p-button-secondary p-3 text-base rounded-xl font-bold"
            (click)="onComplete('CANCELLED')"
            [disabled]="loading()">
          </button>
        </div>

        <div class="mt-6 text-center text-xs text-slate-500">
          * Les coordonnées de votre carte bancaire ne transitent jamais par le portail ONAS.
        </div>
      </p-card>
    </div>
  `
})
export class MockSmtCheckoutComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private http = inject(HttpClient);

  paymentId = signal<string>('');
  amount = signal<string>('0.000');
  extTxId = signal<string>('');
  numeroDemande = signal<string>('');
  loading = signal<boolean>(false);

  ngOnInit() {
    this.route.queryParams.subscribe(params => {
      this.paymentId.set(params['paymentId'] || '');
      this.amount.set(params['amount'] || '0.000');
      this.extTxId.set(params['extTxId'] || '');
      this.numeroDemande.set(params['numero'] || '');
    });
  }

  onComplete(status: string) {
    this.loading.set(true);
    const backendApiBase = environment.endPoint; // e.g. http://localhost:5000/api
    const backendRoot = backendApiBase.replace(/\/api$/, '');

    const callbackPayload = {
      paymentId: this.paymentId(),
      externalTransactionId: this.extTxId(),
      responseCode: status,
      authCode: status === 'SUCCESS' ? 'AUTH-MOCK-OK' : '',
      failureReason: status === 'REJECTED' ? 'Solde insuffisant' : status === 'CANCELLED' ? 'Annulé par l\'utilisateur' : ''
    };

    // 1. Call server-to-server callback
    this.http.post(`${backendApiBase}/paiement/callback`, callbackPayload).subscribe({
      next: () => {
        // 2. Redirect to success/failure return endpoint
        if (status === 'SUCCESS') {
          window.location.href = `${backendRoot}/api/paiement/return/success?paymentId=${this.paymentId()}&extTxId=${this.extTxId()}`;
        } else {
          window.location.href = `${backendRoot}/api/paiement/return/failure?paymentId=${this.paymentId()}&extTxId=${this.extTxId()}&message=${encodeURIComponent(callbackPayload.failureReason)}`;
        }
      },
      error: (err) => {
        console.error('Mock SMT Callback error', err);
        // Fallback redirection anyway
        if (status === 'SUCCESS') {
          window.location.href = `${backendRoot}/api/paiement/return/success?paymentId=${this.paymentId()}&extTxId=${this.extTxId()}`;
        } else {
          window.location.href = `${backendRoot}/api/paiement/return/failure?paymentId=${this.paymentId()}&extTxId=${this.extTxId()}&message=${encodeURIComponent(callbackPayload.failureReason)}`;
        }
      }
    });
  }
}
