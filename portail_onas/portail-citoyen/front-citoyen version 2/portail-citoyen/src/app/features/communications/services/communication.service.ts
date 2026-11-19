import { Injectable } from '@angular/core';
import { HttpResponse } from '@angular/common/http';
import { Observable } from 'rxjs';
import { BaseApiService } from '../../../core/services/base-api.service';
import { CommunicationThread, CommunicationMessage } from '../models/communication.models';

@Injectable({
  providedIn: 'root'
})
export class CommunicationService extends BaseApiService {

  getThread(id: string): Observable<CommunicationThread> {
    return this.get<CommunicationThread>(`/citizen/notifications/${id}/thread`);
  }

  reply(id: string, message: string, files: File[]): Observable<CommunicationMessage> {
    const formData = new FormData();
    formData.append('message', message);
    if (files && files.length > 0) {
      files.forEach((file) => {
        formData.append('files', file, file.name);
      });
    }
    return this.http.post<CommunicationMessage>(`${this.baseUrl}/citizen/notifications/${id}/reply`, formData);
  }

  downloadAttachment(threadId: string, attachmentId: string): Observable<HttpResponse<Blob>> {
    return this.http.get(`${this.baseUrl}/citizen/notifications/${threadId}/attachments/${attachmentId}`, {
      observe: 'response',
      responseType: 'blob'
    });
  }
}
