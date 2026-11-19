import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import { Encaissement } from '../models/encaissement.model';
import {
  AdminPaymentSearchCriteria,
  AdminPaymentSearchResult,
  AdminPaymentDetail,
  MarkPaymentProcessedRequest,
  MarkPaymentProcessedResult
} from '../models/admin-payment.model';

@Injectable({
  providedIn: 'root',
})
export class PaiementService {
  private http = inject(HttpClient);
  private smtUrl = `${environment.endPoint}/newpaiement`;
  private pttUrl = `${environment.endPoint}/pttpaiement`;
  private adminPaymentUrl = `${environment.endPoint}/admin/payments`;

  proceedPaySMT(encaissement: Encaissement): Observable<any> {
    const payload = { ...encaissement, usr: undefined };
    return this.http.post(`${this.smtUrl}/proceedpay`, payload);
  }

  proceedPayPTT(encaissement: Encaissement): Observable<any> {
    const payload = { ...encaissement, usr: undefined };
    return this.http.post(`${this.pttUrl}/proceedpay`, payload);
  }

  verifEncaissementPTT(idref: string): Observable<any> {
    return this.http.get(`${this.pttUrl}/verifEncaissement/${idref}`);
  }

  getPaymentsBySearch(criteria: any): Observable<any[]> {
    return this.http.post<any[]>(`${environment.endPoint}/Encaissement/getpaiementbysearch`, criteria);
  }

  getPaymentsNotConfirm(criteria: any): Observable<any[]> {
    return this.http.post<any[]>(`${environment.endPoint}/Encaissement/getpaiementNotConfirm`, criteria);
  }

  confirmPayment(initPaiementTraced: any): Observable<any> {
    return this.http.post<any>(`${environment.endPoint}/Encaissement/confirmerPaiement`, initPaiementTraced);
  }

  // --- Branchement Devis Payments (Phase 7B) ---

  searchBranchementPayments(criteria: AdminPaymentSearchCriteria): Observable<AdminPaymentSearchResult> {
    let params = new HttpParams();
    if (criteria.referenceDemande) params = params.set('referenceDemande', criteria.referenceDemande);
    if (criteria.dateFrom) params = params.set('dateFrom', criteria.dateFrom);
    if (criteria.dateTo) params = params.set('dateTo', criteria.dateTo);
    if (criteria.paymentMethod) params = params.set('paymentMethod', criteria.paymentMethod);
    if (criteria.status) params = params.set('status', criteria.status);
    if (criteria.isProcessedByAdmin !== undefined && criteria.isProcessedByAdmin !== null) {
      params = params.set('isProcessedByAdmin', criteria.isProcessedByAdmin.toString());
    }
    if (criteria.page) params = params.set('page', criteria.page.toString());
    if (criteria.pageSize) params = params.set('pageSize', criteria.pageSize.toString());

    return this.http.get<AdminPaymentSearchResult>(`${this.adminPaymentUrl}/search`, { params });
  }

  getBranchementPaymentDetail(id: string): Observable<AdminPaymentDetail> {
    return this.http.get<AdminPaymentDetail>(`${this.adminPaymentUrl}/${id}`);
  }

  getBranchementPaymentProof(id: string, download: boolean = true): Observable<Blob> {
    return this.http.get(`${this.adminPaymentUrl}/${id}/proof`, {
      params: { download: download.toString() },
      responseType: 'blob'
    });
  }

  getBranchementPaymentCommitment(id: string, download: boolean = true): Observable<Blob> {
    return this.http.get(`${this.adminPaymentUrl}/${id}/commitment`, {
      params: { download: download.toString() },
      responseType: 'blob'
    });
  }

  getBranchementWebDocument(id: string, download: boolean = true): Observable<Blob> {
    return this.http.get(`${this.adminPaymentUrl}/${id}/document-web`, {
      params: { download: download.toString() },
      responseType: 'blob'
    });
  }

  markPaymentProcessed(id: string, request?: MarkPaymentProcessedRequest): Observable<MarkPaymentProcessedResult> {
    return this.http.post<MarkPaymentProcessedResult>(`${this.adminPaymentUrl}/${id}/mark-processed`, request || {});
  }
}

