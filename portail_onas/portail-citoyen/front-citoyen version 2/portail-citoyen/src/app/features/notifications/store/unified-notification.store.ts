import { inject, Injectable, signal, computed } from '@angular/core';
import { finalize } from 'rxjs';
import { UnifiedNotificationService } from '../services/unified-notification.service';
import { UnifiedNotification, MessageCenterItem } from '../models/unified-notification.model';

const isCommunication = (n: any): boolean => {
  const event = (n.eventType || n.EventType || '').toUpperCase();
  const action = (n.actionType || n.ActionType || '').toUpperCase();
  return event === 'COMMUNICATION_RECEIVED' || action === 'OPEN_COMMUNICATION';
};

const isUnread = (n: any): boolean => {
  const read = n.isRead ?? n.IsRead;
  return !(read === true || read === 'true' || read === 1 || read === '1');
};

@Injectable({
  providedIn: 'root',
})
export class UnifiedNotificationStore {
  private service = inject(UnifiedNotificationService);

  // State
  private _allNotifications = signal<UnifiedNotification[]>([]);
  private _loading = signal<boolean>(false);
  private _page = signal<number>(1);
  private _pageSize = signal<number>(10);
  private _filter = signal<'all' | 'unread' | 'actions'>('all');
  private _error = signal<string | null>(null);

  // Selectors
  readonly loading = this._loading.asReadonly();
  readonly page = this._page.asReadonly();
  readonly pageSize = this._pageSize.asReadonly();
  readonly filter = this._filter.asReadonly();
  readonly error = this._error.asReadonly();

  // Computed totals
  readonly total = computed(() => this._allNotifications().filter(n => !isCommunication(n)).length);
  readonly totalCount = computed(() => this._allNotifications().filter(n => !isCommunication(n)).length);
  
  readonly unreadCount = computed(() => 
    this._allNotifications().filter(n => isUnread(n) && !isCommunication(n)).length
  );

  private _unreadMessagesCount = signal<number>(0);
  readonly unreadMessagesCount = this._unreadMessagesCount.asReadonly();

  private _messageCenterItems = signal<MessageCenterItem[]>([]);
  readonly recentMessages = this._messageCenterItems.asReadonly();

  readonly actionsRequiredCount = computed(() => 
    this._allNotifications().filter(n => 
      isUnread(n) && !isCommunication(n) && (
        (n.actionType === 'UPLOAD_COMPLEMENTARY_DOCUMENTS' && !n.complementSubmitted) || 
        n.actionType === 'PAY_QUOTE' || 
        n.actionType === 'UPLOAD_ROAD_AUTHORIZATION' || 
        n.actionType === 'SIGN_PAYMENT_COMMITMENT'
      )
    ).length
  );

  // Filtered list based on active tab
  readonly notifications = computed(() => {
    const list = this._allNotifications().filter(n => !isCommunication(n));
    const activeFilter = this._filter();
    
    let filtered = list;
    if (activeFilter === 'unread') {
      filtered = list.filter(n => isUnread(n));
    } else if (activeFilter === 'actions') {
      filtered = list.filter(n => 
        isUnread(n) && (
          (n.actionType === 'UPLOAD_COMPLEMENTARY_DOCUMENTS' && !n.complementSubmitted) || 
          n.actionType === 'PAY_QUOTE' || 
          n.actionType === 'UPLOAD_ROAD_AUTHORIZATION' || 
          n.actionType === 'SIGN_PAYMENT_COMMITMENT'
        )
      );
    }

    // Apply pagination
    const startIndex = (this._page() - 1) * this._pageSize();
    return filtered.slice(startIndex, startIndex + this._pageSize());
  });

  // Get total count of current filter for pagination
  readonly filteredTotal = computed(() => {
    const list = this._allNotifications().filter(n => !isCommunication(n));
    const activeFilter = this._filter();
    if (activeFilter === 'all') return list.length;
    if (activeFilter === 'unread') return list.filter(n => isUnread(n)).length;
    if (activeFilter === 'actions') return list.filter(n => 
      isUnread(n) && (
        (n.actionType === 'UPLOAD_COMPLEMENTARY_DOCUMENTS' && !n.complementSubmitted) || 
        n.actionType === 'PAY_QUOTE' || 
        n.actionType === 'UPLOAD_ROAD_AUTHORIZATION' || 
        n.actionType === 'SIGN_PAYMENT_COMMITMENT'
      )
    ).length;
    return 0;
  });

  // Bell Panel limit (top 5 notifications)
  readonly recentNotifications = computed(() => {
    return this._allNotifications().filter(n => !isCommunication(n)).slice(0, 5);
  });

  // Actions
  loadNotifications() {
    this._loading.set(true);
    this._error.set(null);
    this.service.getNotifications(1, 1000, undefined)
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (res) => {
          this._allNotifications.set(res.items);
          this.loadUnreadMessagesCount();
          this.loadMessageCenterItems();
        },
        error: (err) => {
          this._error.set(err.message || 'Failed to load notifications');
          console.error('Failed to load notifications:', err);
        }
      });
  }

  loadMessageCenterItems() {
    this.service.getMessageCenterItems().subscribe({
      next: (items) => {
        this._messageCenterItems.set(items);
      },
      error: (err) => console.error('Failed to load message center items:', err)
    });
  }

  loadUnreadMessagesCount() {
    this.service.getUnreadMessagesCount().subscribe({
      next: (res) => {
        this._unreadMessagesCount.set(res.unreadCount);
      },
      error: (err) => console.error('Failed to load unread messages count:', err)
    });
  }

  loadUnreadCount() {
    this.loadNotifications();
    this.loadUnreadMessagesCount();
    this.loadMessageCenterItems();
  }

  loadRecent() {
    this.loadNotifications();
    this.loadMessageCenterItems();
  }

  markAsRead(id: string) {
    this.service.markAsRead(id).subscribe({
      next: () => {
        // Optimistic local update to avoid full reload delay
        this._allNotifications.update(list => 
          list.map(n => n.id === id ? { ...n, isRead: true, readAt: new Date().toISOString() } : n)
        );
        this.loadUnreadMessagesCount();
      },
      error: (err) => console.error('Failed to mark notification as read:', err)
    });
  }

  markAllAsRead() {
    this.service.markAllAsRead().subscribe({
      next: () => {
        // Optimistic local update
        this._allNotifications.update(list => 
          list.map(n => ({ ...n, isRead: true, readAt: new Date().toISOString() }))
        );
      },
      error: (err) => console.error('Failed to mark all as read:', err)
    });
  }

  setFilter(filter: 'all' | 'unread' | 'actions') {
    this._filter.set(filter);
    this._page.set(1); // Reset page on filter change
  }

  setPage(page: number) {
    this._page.set(page);
  }

  setPageSize(pageSize: number) {
    this._pageSize.set(pageSize);
    this._page.set(1); // Reset page on size change
  }
}
