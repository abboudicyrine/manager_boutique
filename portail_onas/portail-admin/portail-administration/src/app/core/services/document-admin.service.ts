import { Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { BaseApiService } from './base-api.service';

export interface DocumentReadDto {
  id: string;
  source: string;
  module: string;
  entityType: string;
  entityId: string;
  numeroDossier?: string;
  citizenId?: string;
  documentType?: string;
  originalFileName: string;
  extension: string;
  mimeType: string;
  size: number;
  uploadedBy?: string;
  uploadedAtUtc: string;
  status: string;
  canPreview: boolean;
  canDownload: boolean;
}

export interface DocumentReadPagedResult {
  items: DocumentReadDto[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface DocumentSearchRequest {
  page: number;
  pageSize: number;
  search?: string;
  module?: string;
  documentType?: string;
  status?: string;
  citizenId?: string;
  numeroDossier?: string;
  fromDate?: string;
  toDate?: string;
}

export interface DocumentAuditDto {
  id: string;
  documentId: string;
  action: string;
  user: string;
  dateUtc: string;
  oldStatus?: string;
  newStatus?: string;
  reason?: string;
}

export interface DocumentAuditPagedResult {
  items: DocumentAuditDto[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export interface DocumentIntegrityResultDto {
  documentId: string;
  exists: boolean;
  status: string;
  sizeMatches: boolean;
  hashAvailable: boolean;
  hashMatches: boolean;
  checkedAtUtc: string;
}

export interface DocumentIntegritySummaryDto {
  totalDocuments: number;
  active: number;
  archived: number;
  softDeleted: number;
  missingFiles: number;
  orphanFiles: number;
  lastCheckUtc?: string;
}

export interface DocumentIntegrityScanStatusDto {
  status: string;
  startedAtUtc?: string;
  completedAtUtc?: string;
  checkedDocuments: number;
}

@Injectable({
  providedIn: 'root'
})
export class DocumentAdminService extends BaseApiService {

  searchDocuments(criteria: DocumentSearchRequest): Observable<DocumentReadPagedResult> {
    return this.get<DocumentReadPagedResult>('/admin/documents', criteria);
  }

  getDocumentById(id: string): Observable<DocumentReadDto> {
    return this.get<DocumentReadDto>(`/admin/documents/${id}`);
  }

  previewDocument(id: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/admin/documents/${id}/preview`, {
      responseType: 'blob'
    });
  }

  downloadDocument(id: string): Observable<Blob> {
    return this.http.get(`${this.baseUrl}/admin/documents/${id}/download`, {
      responseType: 'blob'
    });
  }

  archiveDocument(id: string, reason: string): Observable<any> {
    return this.post(`/admin/documents/${id}/archive`, { reason });
  }

  restoreDocument(id: string): Observable<any> {
    return this.post(`/admin/documents/${id}/restore`, {});
  }

  softDeleteDocument(id: string, reason: string): Observable<any> {
    return this.post(`/admin/documents/${id}/soft-delete`, { reason });
  }

  getDocumentAuditLogs(id: string, page: number, pageSize: number): Observable<DocumentAuditPagedResult> {
    return this.get<DocumentAuditPagedResult>(`/admin/documents/${id}/audit`, { page, pageSize });
  }

  checkDocumentIntegrity(id: string): Observable<DocumentIntegrityResultDto> {
    return this.post<DocumentIntegrityResultDto>(`/admin/documents/${id}/integrity-check`, {});
  }

  getIntegritySummary(): Observable<DocumentIntegritySummaryDto> {
    return this.get<DocumentIntegritySummaryDto>('/admin/documents/integrity/summary');
  }

  startIntegrityScan(): Observable<any> {
    return this.post('/admin/documents/integrity/scan', {});
  }

  getIntegrityScanStatus(): Observable<DocumentIntegrityScanStatusDto> {
    return this.get<DocumentIntegrityScanStatusDto>('/admin/documents/integrity/status');
  }
}
