import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { TranslateModule } from '@ngx-translate/core';
import { UnifiedNotificationStore } from '../../../notifications/store/unified-notification.store';
import { LanguageService } from '../../../../core/services/language.service';
import { EmptyStateComponent } from '../../../../shared/components/empty-state.component';
import { UnifiedNotification } from '../../../notifications/models/unified-notification.model';
import { getNotificationAction } from '../../../notifications/models/branchement-notification.model';

@Component({
  selector: 'app-notifications-list',
  standalone: true,
  imports: [
    CommonModule,
    TableModule,
    ButtonModule,
    RouterModule,
    TranslateModule,
    EmptyStateComponent
  ],
  template: `
    <div [dir]="languageService.isCurrent('ar') ? 'rtl' : 'ltr'" class="w-full">
      @if (store.loading()) {
        <div class="flex flex-col items-center justify-center py-8">
          <i class="pi pi-spin pi-spinner text-onas-ui-text-accent mb-3" style="font-size: 2rem"></i>
          <span class="text-onas-text-muted font-bold">{{ 'loading' | translate }}...</span>
        </div>
      } @else if (store.total() === 0) {
        <div class="py-6 flex justify-center">
          <app-empty-state 
            [title]="'notifications.no_data' | translate" 
            [description]="('dashboard.error' | translate)" 
            icon="pi pi-bell-slash"
            class="w-full max-w-md">
          </app-empty-state>
        </div>
      } @else {
        <!-- Desktop Table Layout -->
        <div class="hidden md:block overflow-x-auto w-full rounded-xl overflow-hidden border border-onas-border-card">
          <p-table [value]="store.recentNotifications()" styleClass="onas-sic-table border-0">
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-card/50">
                <th style="width: 50%; text-align: start;">{{ 'notifications.notification' | translate }}</th>
                <th style="width: 18%; text-align: start;">{{ 'notifications.date' | translate }}</th>
                <th style="width: 15%; text-align: start;">{{ 'notifications.request' | translate }}</th>
                <th style="width: 17%; text-align: start;">Action</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-notif>
              <tr [ngClass]="{'unread-row': !notif.isRead}" class="border-b border-onas-border-card/30 last:border-0 hover:bg-onas-bg-soft transition-colors">
                
                <!-- Notification Column (50%) -->
                <td style="text-align: start; width: 50%;">
                  <div style="display: flex; flex-direction: column; gap: 0.25rem;">
                    <span class="font-bold text-sm text-onas-text-title">
                      {{ languageService.isCurrent('ar') ? notif.titleAr : notif.titleFr }}
                    </span>
                    <span class="text-xs text-onas-text-muted text-truncate-2">
                      {{ languageService.isCurrent('ar') ? notif.messageAr : notif.messageFr }}
                    </span>
                  </div>
                </td>
                
                <!-- Date Column (18%) -->
                <td style="text-align: start; width: 18%;" class="text-sm text-onas-text-muted">
                  {{ formatDate(notif) }}
                </td>
                
                <!-- Demande Column (15%) -->
                <td style="text-align: start; width: 15%;">
                  @if (notif.numeroDemande) {
                    <span class="font-bold bg-gray-100 dark:bg-gray-800 text-gray-700 dark:text-gray-300 px-2 py-1 border-round text-xs">
                      {{ notif.numeroDemande }}
                    </span>
                  }
                </td>
                
                <!-- Action Column (17%) -->
                <td style="text-align: start; width: 17%;">
                  @if (hasNotificationAction(notif)) {
                    <button pButton 
                            [label]="getActionButtonLabel(notif) | translate" 
                            icon="pi pi-angle-double-right"
                            class="p-button-outlined p-button-sm border-round-lg font-bold py-1.5 px-2 text-xs w-full"
                            (click)="onActionClick(notif)">
                    </button>
                  }
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>

        <!-- Mobile Card Layout -->
        <div class="block md:hidden flex flex-col gap-3">
          @for (notif of store.recentNotifications(); track $index) {
            <div class="mobile-card p-4 rounded-xl border border-onas-border-card bg-onas-bg-card" [ngClass]="{'unread': !notif.isRead}">
              <div class="flex flex-col gap-2">
                <div class="flex items-center justify-between gap-2 flex-wrap">
                  <span class="font-bold text-sm text-onas-text-title">
                    {{ languageService.isCurrent('ar') ? notif.titleAr : notif.titleFr }}
                  </span>
                </div>
                
                <div class="text-xs text-onas-text-body leading-relaxed">
                  {{ languageService.isCurrent('ar') ? notif.messageAr : notif.messageFr }}
                </div>
                
                <div class="flex justify-between items-center text-xs text-onas-text-muted border-t border-onas-border-subtle/50 pt-2 mt-1">
                  <span>{{ 'notifications.date' | translate }}: {{ formatDate(notif) }}</span>
                </div>

                @if (notif.numeroDemande) {
                  <div class="text-xs text-onas-text-muted flex items-center gap-1">
                    <span class="font-bold">{{ 'notifications.request' | translate }}:</span>
                    <span class="font-bold bg-gray-100 dark:bg-gray-800 text-gray-700 dark:text-gray-300 px-2 py-0.5 border-round">
                      {{ notif.numeroDemande }}
                    </span>
                  </div>
                }

                @if (hasNotificationAction(notif)) {
                  <div class="pt-2">
                    <button pButton 
                            [label]="getActionButtonLabel(notif) | translate" 
                            icon="pi pi-angle-double-right"
                            class="p-button-outlined p-button-sm font-bold w-full"
                            (click)="onActionClick(notif)">
                    </button>
                  </div>
                }
              </div>
            </div>
          }
        </div>
      }
    </div>
  `,
  styles: [`
    ::ng-deep .onas-sic-table {
      border-collapse: separate;
      border-spacing: 0;
      width: 100%;
      border-radius: 12px;
      overflow: hidden;
      border: 0;
      
      .p-datatable-thead > tr > th {
        background-color: #0b4974 !important; /* Bleu ONAS */
        color: #ffffff !important; /* Texte blanc */
        font-weight: 700;
        padding: 1rem 0.75rem !important;
        border: none;
      }
      
      .p-datatable-tbody > tr {
        background-color: var(--surface-card);
        transition: background-color 0.2s;
        border-bottom: 1px solid var(--surface-border);
        
        &:hover {
          background-color: var(--surface-hover) !important;
        }
        
        &.unread-row {
          background-color: rgba(59, 130, 246, 0.02);
          &:hover {
            background-color: rgba(59, 130, 246, 0.04) !important;
          }
        }
        
        td {
          padding: 1rem 0.75rem !important;
          border: none;
          vertical-align: middle !important;
        }
      }
    }

    .mobile-card {
      border-inline-start: 4px solid transparent;
      &.unread {
        background-color: rgba(59, 130, 246, 0.02);
        border-inline-start: 4px solid var(--primary-color);
      }
    }

    .text-truncate-2 {
      display: -webkit-box;
      -webkit-line-clamp: 2;
      -webkit-box-orient: vertical;
      overflow: hidden;
      line-height: 1.4;
    }
  `]
})
export class NotificationsListComponent implements OnInit {
  protected store = inject(UnifiedNotificationStore);
  protected languageService = inject(LanguageService);
  private router = inject(Router);

  ngOnInit() {
    this.store.loadNotifications();
  }

  formatDate(notif: any): string {
    const dateString = notif.createdAt;
    const legacyDate = notif.legacyDate;
    
    let date: Date;
    if (dateString) {
      date = new Date(dateString);
    } else if (legacyDate) {
      const parts = legacyDate.split(' ');
      if (parts.length >= 1) {
        const dateParts = parts[0].split('/');
        if (dateParts.length === 3) {
          const day = parseInt(dateParts[0], 10);
          const month = parseInt(dateParts[1], 10) - 1;
          const year = parseInt(dateParts[2], 10);
          let hours = 0;
          let mins = 0;
          if (parts.length >= 2) {
            const timeParts = parts[1].split(':');
            if (timeParts.length >= 2) {
              hours = parseInt(timeParts[0], 10);
              mins = parseInt(timeParts[1], 10);
            }
          }
          date = new Date(year, month, day, hours, mins);
        } else {
          date = new Date(legacyDate);
        }
      } else {
        date = new Date(legacyDate);
      }
    } else {
      return '';
    }

    if (isNaN(date.getTime())) {
      return legacyDate || '';
    }

    const day = String(date.getDate()).padStart(2, '0');
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const year = date.getFullYear();
    const hours = String(date.getHours()).padStart(2, '0');
    const mins = String(date.getMinutes()).padStart(2, '0');
    
    const isAr = this.languageService.isCurrent('ar');
    if (isAr) {
      return `${day}/${month}/${year} ${hours}:${mins}`;
    }
    return `${day}/${month}/${year} à ${hours}:${mins}`;
  }

  hasNotificationAction(notif: UnifiedNotification): boolean {
    return getNotificationAction(notif).hasAction;
  }

  getActionButtonLabel(notif: UnifiedNotification): string {
    return getNotificationAction(notif).labelKey;
  }

  onActionClick(notif: UnifiedNotification) {
    this.store.markAsRead(notif.id);
    const action = getNotificationAction(notif);
    if (action.hasAction && action.route.length > 0) {
      this.router.navigate(action.route, { queryParams: action.queryParams });
    }
  }
}
