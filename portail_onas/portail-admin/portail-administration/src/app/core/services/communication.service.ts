import { Injectable } from '@angular/core';
import { HttpClient, HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { BaseApiService } from './base-api.service';
import { 
  CommunicationSearchRequest, 
  CommunicationSearchResponse, 
  CreateCommunicationRequest, 
  UpdateCommunicationRequest, 
  CommunicationThread, 
  CommunicationMessage 
} from '../models/communication.model';

@Injectable({
  providedIn: 'root',
})
export class CommunicationService extends BaseApiService {

  search(request: CommunicationSearchRequest): Observable<CommunicationSearchResponse> {
    return this.get<CommunicationSearchResponse>('/admin/notifications/search', request);
  }

  create(request: CreateCommunicationRequest): Observable<CommunicationThread> {
    return this.post<CommunicationThread>('/admin/notifications', request);
  }

  update(id: string, request: UpdateCommunicationRequest): Observable<CommunicationThread> {
    return this.put<CommunicationThread>(`/admin/notifications/${id}`, request);
  }

  updateMessage(threadId: string, messageId: string, content: string): Observable<CommunicationMessage> {
    return this.put<CommunicationMessage>(`/admin/notifications/${threadId}/messages/${messageId}`, { content });
  }

  getThread(id: string): Observable<CommunicationThread> {
    return this.get<CommunicationThread>(`/admin/notifications/${id}/thread`);
  }

  reply(id: string, message: string): Observable<CommunicationMessage> {
    return this.post<CommunicationMessage>(`/admin/notifications/${id}/reply`, { message });
  }

  close(id: string): Observable<CommunicationThread> {
    return this.post<CommunicationThread>(`/admin/notifications/${id}/close`, {});
  }

  downloadAttachment(threadId: string, attachmentId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/admin/notifications/${threadId}/attachments/${attachmentId}`, {
      observe: 'response',
      responseType: 'blob'
    });
  }

  getQuotes(demandeId: string): Observable<any> {
    return this.http.get<any>(`${this.baseUrl}/paiement/devis/${demandeId}`);
  }
}
