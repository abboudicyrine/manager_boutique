import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { UnifiedNotification, MessageCenterItem } from '../models/unified-notification.model';
import { PagedResult } from '../models/branchement-notification.model';

@Injectable({
  providedIn: 'root',
})
export class UnifiedNotificationService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/notifications/all`;

  getUnreadCount(): Observable<{ count: number }> {
    return this.http.get<{ count: number }>(`${this.url}/unread-count`);
  }

  getUnreadMessagesCount(): Observable<{ unreadCount: number }> {
    return this.http.get<{ unreadCount: number }>(`${environment.endPoint}/citizen/notifications/unread-count`);
  }

  getMessageCenterItems(): Observable<MessageCenterItem[]> {
    return this.http.get<MessageCenterItem[]>(`${environment.endPoint}/citizen/notifications/message-center`);
  }

  getNotifications(
    page: number = 1,
    pageSize: number = 20,
    isRead?: boolean
  ): Observable<PagedResult<UnifiedNotification>> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (isRead !== undefined && isRead !== null) {
      params = params.set('isRead', isRead.toString());
    }

    return this.http.get<PagedResult<UnifiedNotification>>(this.url, { params });
  }

  getRecentNotifications(limit: number = 10): Observable<UnifiedNotification[]> {
    return this.http.get<UnifiedNotification[]>(`${this.url}/recent`, {
      params: new HttpParams().set('limit', limit.toString()),
    });
  }

  markAsRead(id: string): Observable<{ success: boolean }> {
    return this.http.put<{ success: boolean }>(`${this.url}/${id}/mark-as-read`, {});
  }

  markAllAsRead(): Observable<{ success: boolean; count: number }> {
    return this.http.put<{ success: boolean; count: number }>(`${this.url}/mark-all-as-read`, {});
  }
}
