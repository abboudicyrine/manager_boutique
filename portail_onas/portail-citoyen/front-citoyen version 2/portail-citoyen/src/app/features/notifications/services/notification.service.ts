import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../../../environments/environment';
import { Notification } from '../models/notification.model';

@Injectable({
  providedIn: 'root',
})
export class NotificationService {
  private http = inject(HttpClient);
  private url = `${environment.endPoint}/notification`;

  listNotificationByUser(): Observable<Notification[]> {
    return this.http.get<Notification[]>(`${this.url}/listnotifbyiduser`);
  }

  nbreNotificationByUser(): Observable<number> {
    return this.http.get<number>(`${this.url}/nbrenotifbyiduser`);
  }
}
