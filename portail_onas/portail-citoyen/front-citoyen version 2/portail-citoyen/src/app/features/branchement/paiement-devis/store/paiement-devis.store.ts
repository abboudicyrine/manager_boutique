import { Injectable, computed, signal, inject } from '@angular/core';
import { finalize } from 'rxjs/operators';
import { PaiementDevisService } from '../services/paiement-devis.service';
import { PaymentQuoteContext, QuoteOption, PaymentMethod, FacilitySimulationResult, PaymentStatus, FacilityCommitmentDto, FacilityValidationResultDto } from '../models/paiement-devis.model';

@Injectable({
  providedIn: 'root'
})
export class PaiementDevisStore {
  private service = inject(PaiementDevisService);

  // Raw Signals (State)
  private _context = signal<PaymentQuoteContext | null>(null);
  private _selectedQuoteId = signal<string | null>(null);
  private _selectedPaymentMethod = signal<PaymentMethod | null>(null);
  private _simulation = signal<FacilitySimulationResult | null>(null);
  
  private _uploadedProof = signal<File | null>(null);
  private _proofReference = signal<string>('');
  private _uploadedCommitment = signal<File | null>(null);
  private _facilityCommitment = signal<FacilityCommitmentDto | null>(null);
  
  private _loadingContext = signal<boolean>(false);
  private _calculating = signal<boolean>(false);
  private _uploading = signal<boolean>(false);
  private _uploadingCommitment = signal<boolean>(false);
  private _validatingFacility = signal<boolean>(false);
  private _submitting = signal<boolean>(false);
  private _redirecting = signal<boolean>(false);
  
  private _error = signal<string | null>(null);
  private _commitmentError = signal<string | null>(null);
  private _activePaymentId = signal<string | null>(null);

  // Public state exposures
  public context = this._context.asReadonly();
  public selectedQuoteId = this._selectedQuoteId.asReadonly();
  public selectedPaymentMethod = this._selectedPaymentMethod.asReadonly();
  public simulation = this._simulation.asReadonly();
  public uploadedProof = this._uploadedProof.asReadonly();
  public proofReference = this._proofReference.asReadonly();
  public uploadedCommitment = this._uploadedCommitment.asReadonly();
  public facilityCommitment = this._facilityCommitment.asReadonly();
  public loadingContext = this._loadingContext.asReadonly();
  public calculating = this._calculating.asReadonly();
  public uploading = this._uploading.asReadonly();
  public uploadingCommitment = this._uploadingCommitment.asReadonly();
  public validatingFacility = this._validatingFacility.asReadonly();
  public submitting = this._submitting.asReadonly();
  public redirecting = this._redirecting.asReadonly();
  public error = this._error.asReadonly();
  public commitmentError = this._commitmentError.asReadonly();
  public activePaymentId = this._activePaymentId.asReadonly();

  // Computed Properties
  public selectedQuote = computed(() => {
    const ctx = this._context();
    const qId = this._selectedQuoteId();
    if (!ctx || !qId) return null;
    return ctx.quotes.find(q => q.id === qId) || null;
  });

  public isExpired = computed(() => {
    return this._context()?.expired || false;
  });

  public isAlreadyPaid = computed(() => {
    return this._context()?.quoteStatus === 'PAID';
  });

  public isQuotePayable = computed(() => {
    const q = this.selectedQuote();
    return !!q && q.selectable && (!this.isExpired() || !!this._context()?.officeValidated);
  });

  public canUseFacility = computed(() => {
    const ctx = this._context();
    const quote = this.selectedQuote();
    return !!ctx?.facilityEligible && !!ctx?.sonedeIndividual && quote?.type === 'FULL_WORKS';
  });

  public canCalculate = computed(() => {
    return this.isQuotePayable() && !this.isAlreadyPaid();
  });

  public canSubmitOfflinePayment = computed(() => {
    const method = this._selectedPaymentMethod();
    const file = this._uploadedProof();
    const ref = this._proofReference();
    const isOffline = method === 'BANK_TRANSFER' || method === 'CCP_TRANSFER';
    return isOffline && !!file && !!ref.trim() && this.isQuotePayable();
  });

  public canGenerateCommitment = computed(() => {
    const sim = this._simulation();
    return !!sim && sim.valid && this.isQuotePayable();
  });

  public hasValidSignedCommitment = computed(() => {
    const commitment = this._facilityCommitment();
    const sim = this._simulation();
    const selectedQuote = this.selectedQuote();
    if (!commitment || !sim || !sim.valid || !selectedQuote) return false;
    if (commitment.quoteId && commitment.quoteId !== selectedQuote.id) return false;
    const amountsMatch = Math.abs((commitment.firstPaymentAmount ?? 0) - (sim.firstPaymentAmount ?? 0)) < 0.001;
    const durationMatches = (commitment.durationYears ?? 0) === (sim.durationYears ?? 0);
    return amountsMatch && durationMatches && !!commitment.fileName;
  });

  public isCommitmentStale = computed(() => {
    const commitment = this._facilityCommitment();
    const sim = this._simulation();
    const selectedQuote = this.selectedQuote();
    if (!commitment || !selectedQuote) return false;
    if (commitment.quoteId && commitment.quoteId !== selectedQuote.id) return false;
    if (!sim || !sim.valid) return true;
    const amountsMatch = Math.abs((commitment.firstPaymentAmount ?? 0) - (sim.firstPaymentAmount ?? 0)) < 0.001;
    const durationMatches = (commitment.durationYears ?? 0) === (sim.durationYears ?? 0);
    return !amountsMatch || !durationMatches;
  });

  public canValidateFacility = computed(() => {
    return this.hasValidSignedCommitment() && this.isQuotePayable() && !this._validatingFacility();
  });

  public canProceedWebPayment = computed(() => {
    const method = this._selectedPaymentMethod();
    return this.isQuotePayable() && !this.isAlreadyPaid() && method === 'WEB_CLICK_TO_PAY';
  });

  // Actions
  public loadContext(demandeId: string): void {
    this._loadingContext.set(true);
    this._error.set(null);
    this.service.getQuoteContext(demandeId)
      .pipe(finalize(() => this._loadingContext.set(false)))
      .subscribe({
        next: (ctx) => {
          this._context.set(ctx);
          this._facilityCommitment.set(ctx.facilityCommitment || null);
          // Never auto-select: Citizen explicitly chooses quote
          this._selectedQuoteId.set(null);
          this._selectedPaymentMethod.set(null);
        },
        error: (err) => {
          this._error.set(err?.error?.message || err?.message || 'Erreur lors du chargement du devis.');
        }
      });
  }

  public selectQuote(quoteId: string): void {
    if (this._selectedQuoteId() !== quoteId) {
      this._selectedQuoteId.set(quoteId);
      // Reset payment mode and any temporary mode-specific states when quote changes
      this._selectedPaymentMethod.set(null);
      this._simulation.set(null);
      this._uploadedProof.set(null);
      this._proofReference.set('');
      this._uploadedCommitment.set(null);
      this._activePaymentId.set(null);
      const ctxCommitment = this._context()?.facilityCommitment;
      this._facilityCommitment.set(ctxCommitment?.quoteId === quoteId ? ctxCommitment : null);
    }
  }

  public selectPaymentMethod(method: PaymentMethod): void {
    if (this._selectedPaymentMethod() !== method) {
      this._selectedPaymentMethod.set(method);
      // Reset temporary state belonging to previous mode, keeping selectedQuoteId intact
      this._simulation.set(null);
      this._uploadedProof.set(null);
      this._proofReference.set('');
      this._uploadedCommitment.set(null);
      this._activePaymentId.set(null);
    }
  }

  public setProofReference(ref: string): void {
    this._proofReference.set(ref);
  }

  public setUploadedProof(file: File | null): void {
    this._uploadedProof.set(file);
  }

  public setUploadedCommitment(file: File | null): void {
    this._uploadedCommitment.set(file);
  }

  public invalidateFacilitySimulation(): void {
    this._simulation.set(null);
    this._uploadedCommitment.set(null);
    this._activePaymentId.set(null);
    this._error.set(null);
  }

  // TODO ONAS: REMOVE FACILITY DEV SIMULATION BEFORE PRODUCTION DELIVERY
  public applyDevFacilitySimulation(simulation: FacilitySimulationResult): void {
    this._simulation.set(simulation);
    this._uploadedCommitment.set(null);
    this._activePaymentId.set(null);
    this._error.set(null);
  }

  public simulateFacility(
    firstPayment: number,
    duration: number,
    callbackSuccess?: (res: FacilitySimulationResult) => void,
    callbackError?: (msg: string) => void
  ): void {
    const quoteId = this._selectedQuoteId();
    const ctx = this._context();
    if (!quoteId || !ctx || this._calculating()) return;

    this._calculating.set(true);
    this._error.set(null);
    this.service.simulateFacility({
      demandeId: ctx.demandeId,
      quoteId,
      firstPaymentAmount: firstPayment,
      durationYears: duration
    }).pipe(finalize(() => this._calculating.set(false)))
      .subscribe({
        next: (res) => {
          this._simulation.set(res);
          if (callbackSuccess) {
            callbackSuccess(res);
          }
        },
        error: (err) => {
          this._simulation.set(null);
          const rawMsg = err?.error?.message || err?.message || '';
          const cleanMsg = (rawMsg.includes('ORA-') || rawMsg.includes('Oracle') || rawMsg.includes('Exception'))
            ? 'Le calcul de la facilité de paiement est temporairement indisponible.'
            : (rawMsg || 'Erreur lors du calcul de la simulation.');
          this._error.set(cleanMsg);
          if (callbackError) {
            callbackError(cleanMsg);
          }
        }
      });
  }

  public generateCommitment(firstPayment: number, duration: number, callbackSuccess: () => void): void {
    const quoteId = this._selectedQuoteId();
    const ctx = this._context();
    if (!quoteId || !ctx) return;

    this._submitting.set(true);
    this.service.generateFacilityCommitment({
      demandeId: ctx.demandeId,
      quoteId,
      firstPaymentAmount: firstPayment,
      durationYears: duration
    }).pipe(finalize(() => this._submitting.set(false)))
      .subscribe({
        next: (res) => {
          if (res.success) {
            this._activePaymentId.set(res.paymentId);
            callbackSuccess();
          }
        },
        error: (err) => {
          this._error.set(err?.error?.message || err?.message || 'Erreur lors de la génération de la lettre d\'engagement.');
        }
      });
  }

  public uploadCommitment(callbackSuccess: () => void): void {
    const paymentId = this._activePaymentId();
    const file = this._uploadedCommitment();
    if (!paymentId || !file) return;

    this._uploading.set(true);
    this.service.uploadFacilityCommitment(paymentId, file)
      .pipe(finalize(() => this._uploading.set(false)))
      .subscribe({
        next: (res) => {
          if (res.success) {
            callbackSuccess();
          }
        },
        error: (err) => {
          this._error.set(err?.error?.message || err?.message || 'Erreur lors de la transmission de l\'engagement signé.');
        }
      });
  }

  public uploadSignedCommitmentByQuote(
    file: File,
    callbackSuccess?: (commitment: FacilityCommitmentDto) => void,
    callbackError?: (msg: string) => void
  ): void {
    const ctx = this._context();
    const quote = this.selectedQuote();
    const sim = this._simulation();
    if (!ctx || !quote || !sim) return;

    this._uploadingCommitment.set(true);
    this._commitmentError.set(null);

    this.service.uploadFacilityCommitmentByQuote(
      quote.id,
      ctx.demandeId,
      sim.firstPaymentAmount,
      sim.durationYears,
      file
    ).pipe(finalize(() => this._uploadingCommitment.set(false)))
     .subscribe({
       next: (res) => {
         if (res.commitment) {
           this._facilityCommitment.set(res.commitment);
           if (callbackSuccess) callbackSuccess(res.commitment);
         }
       },
       error: (err) => {
         const rawMsg = err?.error?.message || err?.message || 'Erreur lors du dépôt de la lettre d\'engagement.';
         this._commitmentError.set(rawMsg);
         if (callbackError) callbackError(rawMsg);
       }
     });
  }

  public setFacilityCommitment(commitment: FacilityCommitmentDto | null): void {
    this._facilityCommitment.set(commitment);
  }

  public isAwaitingProofValidation = computed(() => {
    return !!this._context()?.awaitingOfflineProofValidation;
  });

  public pendingOfflinePayment = computed(() => {
    return this._context()?.pendingOfflinePayment || null;
  });

  public uploadPaymentProof(callbackSuccess: () => void): void {
    const ctx = this._context();
    const method = this._selectedPaymentMethod();
    const quoteId = this._selectedQuoteId();
    const file = this._uploadedProof();
    const ref = this._proofReference();
    if (!ctx || !method || !file || !ref || !quoteId) return;

    this._uploading.set(true);
    this.service.uploadPaymentProof(ctx.demandeId, method, ref, file, quoteId)
      .pipe(finalize(() => this._uploading.set(false)))
      .subscribe({
        next: (res) => {
          if (res.success) {
            callbackSuccess();
          }
        },
        error: (err) => {
          this._error.set(err?.error?.message || err?.message || 'Erreur lors de la transmission du justificatif.');
        }
      });
  }

  public initializeWebPayment(): void {
    const ctx = this._context();
    const quoteId = this._selectedQuoteId();
    const method = this._selectedPaymentMethod();
    if (!ctx || !quoteId || !method) return;

    this._redirecting.set(true);
    this.service.proceedWebPayment(ctx.demandeId, quoteId, method)
      .pipe(finalize(() => this._redirecting.set(false)))
      .subscribe({
        next: (res) => {
          if (res.redirectUrl) {
            window.location.assign(res.redirectUrl);
          }
        },
        error: (err) => {
          const errMsg = err?.error?.message || err?.message || '';
          if (errMsg.toLowerCase().includes('inactif') || errMsg.toLowerCase().includes('nouveau devis') || err?.status === 404) {
            this.loadContext(ctx.demandeId);
            this._error.set('Un nouveau devis est disponible. Veuillez le consulter et le valider.');
          } else {
            this._error.set(errMsg || 'Erreur lors de l\'initialisation du paiement en ligne.');
          }
        }
      });
  }

  public validateFacility(
    callbackSuccess?: (res: FacilityValidationResultDto) => void,
    callbackError?: (msg: string) => void
  ): void {
    const quote = this.selectedQuote();
    const ctx = this._context();
    if (!quote || !ctx || this._validatingFacility() || !this.hasValidSignedCommitment()) return;

    this._validatingFacility.set(true);
    this._error.set(null);

    this.service.validateFacilityByQuote(quote.id, ctx.demandeId)
      .pipe(finalize(() => this._validatingFacility.set(false)))
      .subscribe({
        next: (res) => {
          if (res.success) {
            const currentCtx = this._context();
            if (currentCtx) {
              this._context.set({
                ...currentCtx,
                quoteStatus: 'PAID'
              });
            }
            if (callbackSuccess) callbackSuccess(res);
          }
        },
        error: (err) => {
          const rawMsg = err?.error?.message || err?.message || 'Erreur lors de la validation de la facilité de paiement.';
          this._error.set(rawMsg);
          if (callbackError) callbackError(rawMsg);
        }
      });
  }

  public reset(): void {
    this._context.set(null);
    this._selectedQuoteId.set(null);
    this._selectedPaymentMethod.set(null);
    this._simulation.set(null);
    this._uploadedProof.set(null);
    this._proofReference.set('');
    this._uploadedCommitment.set(null);
    this._facilityCommitment.set(null);
    this._uploadingCommitment.set(false);
    this._validatingFacility.set(false);
    this._commitmentError.set(null);
    this._error.set(null);
    this._activePaymentId.set(null);
  }
}
