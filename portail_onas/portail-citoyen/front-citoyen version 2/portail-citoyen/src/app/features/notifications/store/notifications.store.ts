import { inject, Injectable, signal } from '@angular/core';
import { NotificationService } from '../services/notification.service';
import { Notification } from '../models/notification.model';
import { finalize } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class NotificationsStore {
  private notificationService = inject(NotificationService);

  // State
  private _loading = signal<boolean>(false);
  private _error = signal<string | null>(null);
  private _notificationsList = signal<Notification[]>([]);

  // Selectors
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();
  readonly notificationsList = this._notificationsList.asReadonly();

  // Actions
  loadNotifications() {
    this._loading.set(true);
    this._error.set(null);
    this.notificationService.listNotificationByUser()
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: Notification[]) => this._notificationsList.set(data),
        error: (err: any) => {
          this._error.set(err.message || 'Failed to load notifications');
          console.error('Load Notifications Error:', err);
        }
      });
  }
}
