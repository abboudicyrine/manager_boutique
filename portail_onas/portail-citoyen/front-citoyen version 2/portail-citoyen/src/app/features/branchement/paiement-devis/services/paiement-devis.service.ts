import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { BaseApiService } from '../../../../core/services/base-api.service';
import { PaymentQuoteContext, FacilitySimulationRequest, FacilitySimulationResult, FacilityCommitmentDto, FacilityValidationResultDto } from '../models/paiement-devis.model';

@Injectable({
  providedIn: 'root'
})
export class PaiementDevisService extends BaseApiService {

  getQuoteContext(demandeId: string): Observable<PaymentQuoteContext> {
    return this.get<PaymentQuoteContext>(`/paiement/devis/${demandeId}`);
  }

  simulateFacility(request: FacilitySimulationRequest): Observable<FacilitySimulationResult> {
    return this.post<FacilitySimulationResult>('/paiement/facilite/simulate', request);
  }

  generateFacilityCommitment(request: FacilitySimulationRequest): Observable<{ success: boolean, paymentId: string }> {
    return this.post<{ success: boolean, paymentId: string }>('/paiement/facilite/engagement/generate', request);
  }

  uploadFacilityCommitment(paymentId: string, file: File): Observable<{ success: boolean, paymentId: string }> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    formData.append('paymentId', paymentId);
    return this.post<{ success: boolean, paymentId: string }>('/paiement/facilite/engagement/upload', formData);
  }

  uploadPaymentProof(paymentId: string, paymentMethod: string, reference: string, file: File, quoteId?: string): Observable<{ success: boolean, transactionId: string, status: string }> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    formData.append('paymentMethod', paymentMethod);
    formData.append('reference', reference);
    if (quoteId) {
      formData.append('quoteId', quoteId);
    }
    return this.post<{ success: boolean, transactionId: string, status: string }>(`/paiement/${paymentId}/proof`, formData);
  }

  proceedWebPayment(demandeId: string, quoteId: string, paymentMethod: string): Observable<{ paymentId: string, redirectUrl: string, expiresAt: string }> {
    return this.post<{ paymentId: string, redirectUrl: string, expiresAt: string }>('/paiement/proceed', {
      demandeId,
      quoteId,
      paymentMethod
    });
  }

  getQuotePdfUrl(demandeId: string, quoteId: string, download: boolean = false): string {
    return `${this.baseUrl}/paiement/devis/${demandeId}/${quoteId}/document?download=${download}`;
  }

  getCommitmentPdfUrl(paymentId: string): string {
    return `${this.baseUrl}/paiement/facilite/engagement/${paymentId}/document`;
  }

  getQuoteDocument(demandeId: string, quoteId: string, download: boolean = false): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/paiement/devis/${encodeURIComponent(demandeId)}/${encodeURIComponent(quoteId)}/document`,
      {
        params: {
          download: download.toString()
        },
        responseType: 'blob'
      }
    );
  }

  getCommitmentDocument(paymentId: string): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/paiement/facilite/engagement/${encodeURIComponent(paymentId)}/document`,
      {
        responseType: 'blob'
      }
    );
  }

  uploadFacilityCommitmentByQuote(
    quoteId: string,
    demandeId: string,
    firstPaymentAmount: number,
    durationYears: number,
    file: File
  ): Observable<{ success: boolean; paymentId?: string; commitment: FacilityCommitmentDto }> {
    const formData = new FormData();
    formData.append('file', file, file.name);
    formData.append('demandeId', demandeId);
    formData.append('firstPaymentAmount', firstPaymentAmount.toString());
    formData.append('durationYears', durationYears.toString());
    return this.post<{ success: boolean; paymentId?: string; commitment: FacilityCommitmentDto }>(
      `/paiement/devis/${encodeURIComponent(quoteId)}/facility/commitment`,
      formData
    );
  }

  getFacilityCommitmentDocumentByQuote(quoteId: string, download: boolean = false): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/paiement/devis/${encodeURIComponent(quoteId)}/facility/commitment`,
      {
        params: {
          download: download.toString()
        },
        responseType: 'blob'
      }
    );
  }

  getFacilityCommitmentStatusByQuote(quoteId: string): Observable<FacilityCommitmentDto | null> {
    return this.get<FacilityCommitmentDto | null>(
      `/paiement/devis/${encodeURIComponent(quoteId)}/facility/commitment/status`
    );
  }

  validateFacilityByQuote(quoteId: string, demandeId?: string): Observable<FacilityValidationResultDto> {
    const url = `/paiement/devis/${encodeURIComponent(quoteId)}/facility/validate` +
      (demandeId ? `?demandeId=${encodeURIComponent(demandeId)}` : '');
    return this.post<FacilityValidationResultDto>(url, {});
  }
}


