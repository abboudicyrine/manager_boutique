import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { BaseApiService } from './base-api.service';
import { BranchementAdminListDto, BranchementAdminDetailDto, PagedResultDto, AdminDevisDto, FacilityPaymentAdminDto } from '../models/branchement.model';
import { environment } from '../../../environments/environment';

@Injectable({
  providedIn: 'root',
})
export class AdminBranchementService extends BaseApiService {
  private readonly apiUrl = `${environment.endPoint}/Branchement`;

  /**
   * Search connection requests globally for administrators
   */
  search(criteria: any): Observable<PagedResultDto<BranchementAdminListDto>> {
    return this.post<PagedResultDto<BranchementAdminListDto>>('/Branchement/recherche', criteria);
  }

  /**
   * Get request by ID
   */
  getById(id: string): Observable<BranchementAdminDetailDto> {
    return this.get<BranchementAdminDetailDto>(`/Branchement/${id}`);
  }

  /**
   * Validate request and link Oracle SIC prestation number
   */
  validateAdmin(id: string, numeroPrestationSic: string): Observable<BranchementAdminDetailDto> {
    return this.post<BranchementAdminDetailDto>(`/Branchement/${id}/valider`, { numeroPrestationSic });
  }

  /**
   * Reject request
   */
  reject(id: string, motifRejet: string, commentaireRejet?: string): Observable<BranchementAdminDetailDto> {
    return this.post<BranchementAdminDetailDto>(`/Branchement/${id}/rejeter`, { motif: motifRejet, commentaireInterne: commentaireRejet });
  }

  /**
   * Request additional documents (complement)
   */
  requestComplement(id: string, documents: any[], commentaire: string): Observable<BranchementAdminDetailDto> {
    return this.post<BranchementAdminDetailDto>(`/Branchement/${id}/demander-complement`, { documents, commentaire });
  }

  /**
   * Transfer request to a different Arrondissement
   */
  transfer(id: string, codeArrondissement: string, motifTransfert: string): Observable<BranchementAdminDetailDto> {
    return this.post<BranchementAdminDetailDto>(`/Branchement/${id}/changer-arrondissement`, { nouvelArrondissement: codeArrondissement, motif: motifTransfert });
  }

  /**
   * Get physical file blob securely
   */
  getDocument(idBranchement: string, documentId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.apiUrl}/${idBranchement}/documents/${documentId}`, {
      observe: 'response',
      responseType: 'blob'
    });
  }

  /**
   * Update Oracle SIC prestation number after validation
   */
  updateNumeroPrestationSic(id: string, numeroPrestationSic: string, motif: string): Observable<any> {
    return this.put<any>(`/Branchement/${id}/numero-prestation-sic`, { numeroPrestationSic, motif });
  }

  /**
   * Get dynamic list of Arrondissements
   */
  getArrondissements(): Observable<any[]> {
    return this.get<any[]>('/Branchement/arrondissements');
  }

  /**
   * Get synchronized quotes for a branchement request
   */
  getDevis(idBranchement: string): Observable<AdminDevisDto[]> {
    return this.get<AdminDevisDto[]>(`/Branchement/${idBranchement}/devis`);
  }

  /**
   * Stream quote PDF securely via Nuxeo
   */
  getDevisPdf(idBranchement: string, devisId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.apiUrl}/${idBranchement}/devis/${devisId}/document`, {
      observe: 'response',
      responseType: 'blob'
    });
  }

  /**
   * Validate an expired quote exceptionally by Bureau ONAS
   */
  validerDevisBureau(idBranchement: string, devisId: string): Observable<any> {
    return this.post<any>(`/Branchement/${idBranchement}/devis/${devisId}/valider-bureau`, {});
  }

  /**
   * Request voirie authorization for a branchement request
   */
  demanderVoirie(id: string, commentaire?: string): Observable<any> {
    return this.post<any>(`/Branchement/${id}/voirie/demander`, { commentaire });
  }

  /**
   * Validate uploaded voirie authorization
   */
  validerVoirie(id: string, commentaire?: string): Observable<any> {
    return this.post<any>(`/Branchement/${id}/voirie/valider`, { commentaire });
  }

  /**
   * Reject uploaded voirie authorization
   */
  refuserVoirie(id: string, motif: string, commentaire?: string): Observable<any> {
    return this.post<any>(`/Branchement/${id}/voirie/refuser`, { motif, commentaire });
  }

  /**
   * Get facility payment details for a branchement request
   */
  getFacilityPayment(idBranchement: string): Observable<FacilityPaymentAdminDto> {
    return this.get<FacilityPaymentAdminDto>(`/Branchement/${idBranchement}/facility-payment`);
  }

  /**
   * Get signed facility commitment document for preview or download
   */
  getFacilityCommitmentDocument(idBranchement: string, download = false): Observable<HttpResponse<Blob>> {
    const url = `${this.apiUrl}/${idBranchement}/facility-payment/commitment` + (download ? '?download=true' : '');
    return this.http.get(url, {
      observe: 'response',
      responseType: 'blob'
    });
  }
}
