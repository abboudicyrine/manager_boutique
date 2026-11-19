import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Router, RouterModule } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { RippleModule } from 'primeng/ripple';
import { PaginatorModule } from 'primeng/paginator';
import { DividerModule } from 'primeng/divider';
import { TableModule } from 'primeng/table';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { PageHeaderComponent } from '../../../shared/components/page-header.component';
import { UnifiedNotificationStore } from '../store/unified-notification.store';
import { LanguageService } from '../../../core/services/language.service';
import { UnifiedNotification } from '../models/unified-notification.model';
import { getNotificationCategory, getNotificationAction } from '../models/branchement-notification.model';

@Component({
  selector: 'app-notifications-branchement',
  standalone: true,
  imports: [
    CommonModule,
    RouterModule,
    TranslateModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    RippleModule,
    PaginatorModule,
    DividerModule,
    TableModule,
    EmptyStateComponent,
    PageHeaderComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto page-content" [dir]="languageService.isCurrent('ar') ? 'rtl' : 'ltr'">
      
      <!-- Standard PageHeader -->
      <app-page-header 
        [title]="'notifications.title' | translate" 
        [subtitle]="'notifications.subtitle' | translate">
      </app-page-header>

      <!-- Standard Main Centered Card -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden flex flex-col h-full transition-all hover:shadow-lg">
        
        <!-- Card Header -->
        <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex justify-between items-center">
          <div class="flex items-center gap-3">
            <div class="w-10 h-10 bg-primary-50 dark:bg-primary-500/10 rounded-xl flex align-items-center justify-content-center">
              <i class="pi pi-bell text-primary-600 dark:text-primary-400"></i>
            </div>
            <h3 class="text-lg font-black text-onas-text-title tracking-tight">
              {{ 'notifications.list_title' | translate }}
            </h3>
          </div>
          
          <p-button
            icon="pi pi-check-double"
            [label]="'notifications.mark_all_read' | translate"
            severity="secondary"
            [outlined]="true"
            size="small"
            [disabled]="store.unreadCount() === 0"
            (click)="markAllAsRead()">
          </p-button>
        </div>

        <!-- Integrated Filters Tabs -->
        <div class="px-6 py-4 border-b border-onas-border-card bg-onas-bg-soft/10 flex justify-between items-center overflow-x-auto" style="scrollbar-width: none;">
          <div class="flex flex-wrap gap-2">
            <button pButton 
                    [label]="('notifications.all' | translate) + ' (' + store.total() + ')'"
                    [severity]="store.filter() === 'all' ? 'primary' : 'secondary'"
                    [text]="store.filter() !== 'all'"
                    (click)="applyFilter('all')"
                    class="font-bold border-round-lg whitespace-nowrap text-sm">
            </button>
            <button pButton 
                    [label]="('notifications.unread' | translate) + ' (' + store.unreadCount() + ')'"
                    [severity]="store.filter() === 'unread' ? 'primary' : 'secondary'"
                    [text]="store.filter() !== 'unread'"
                    (click)="applyFilter('unread')"
                    class="font-bold border-round-lg whitespace-nowrap text-sm">
            </button>
            <button pButton 
                    [label]="('notifications.actions_required' | translate) + ' (' + store.actionsRequiredCount() + ')'"
                    [severity]="store.filter() === 'actions' ? 'primary' : 'secondary'"
                    [text]="store.filter() !== 'actions'"
                    (click)="applyFilter('actions')"
                    class="font-bold border-round-lg whitespace-nowrap text-sm">
            </button>
          </div>
        </div>

        <!-- Main Content Section -->
        @if (store.loading()) {
          <!-- Loading state -->
          <div class="flex flex-column align-items-center justify-content-center py-8">
            <i class="pi pi-spin pi-spinner text-onas-ui-text-accent mb-3" style="font-size: 3rem"></i>
            <span class="text-onas-text-muted font-bold">Chargement des notifications...</span>
          </div>
        } @else if (store.notifications().length === 0) {
          <!-- Empty State -->
          <div class="py-8 flex justify-content-center">
            <app-empty-state 
              [title]="'notifications.no_data' | translate" 
              [description]="'notifications.no_data_description' | translate" 
              icon="pi pi-bell-slash"
              class="w-full max-w-lg">
            </app-empty-state>
          </div>
        } @else {
          
          <!-- Desktop/Tablet Table Layout -->
          <div class="hidden md:block overflow-x-auto">
            <p-table [value]="store.notifications()" styleClass="onas-notifications-table border-0">
              <ng-template pTemplate="header">
                <tr class="border-b border-onas-border-card/50">
                  <th style="width: 50%; text-align: start;">{{ 'notifications.title' | translate }}</th>
                  <th style="width: 17%; text-align: start;">{{ 'notifications.request_number' | translate }}</th>
                  <th style="width: 15%; text-align: start;">{{ 'notifications.date' | translate }}</th>
                  <th style="width: 18%; text-align: start;">{{ 'notifications.action' | translate }}</th>
                </tr>
              </ng-template>
              <ng-template pTemplate="body" let-notif>
                <tr [ngClass]="{'unread-row': !notif.isRead}" class="border-b border-onas-border-card/30 last:border-0">
                  
                  <!-- Notification Title & Details (50%) -->
                  <td style="text-align: start; width: 50%;">
                    <div style="display: flex; flex-direction: column; gap: 0.25rem;">
                      <div class="flex items-center gap-2 flex-wrap">
                        <span class="font-semibold text-base text-onas-text-title">
                          {{ languageService.isCurrent('ar') ? notif.titleAr : notif.titleFr }}
                        </span>
                      </div>
                      <span class="text-xs text-onas-text-muted text-truncate-2" [pTooltip]="languageService.isCurrent('ar') ? notif.messageAr : notif.messageFr" tooltipPosition="top">
                        {{ languageService.isCurrent('ar') ? notif.messageAr : notif.messageFr }}
                      </span>
                    </div>
                  </td>
                  
                  <!-- Request Number (17%) -->
                  <td style="text-align: start; width: 17%;">
                    @if (notif.numeroDemande) {
                      <span class="font-bold bg-gray-100 dark:bg-gray-800 text-gray-700 dark:text-gray-300 px-2 py-1 border-round text-xs">
                        {{ notif.numeroDemande }}
                      </span>
                    }
                  </td>
                  
                  <!-- Date (15%) -->
                  <td class="text-sm text-onas-text-muted" style="text-align: start; width: 15%;">
                    {{ formatPageDate(notif) }}
                  </td>
                  
                  <!-- Action (18%) -->
                  <td style="text-align: start; width: 18%;">
                    @if (hasNotificationAction(notif)) {
                      <button pButton 
                              [label]="getActionButtonLabel(notif)" 
                              [icon]="getActionButtonIcon(notif)" 
                              class="p-button-outlined p-button-sm border-round-lg font-bold py-2 px-3 w-full"
                              (click)="onActionClick(notif)">
                      </button>
                    }
                  </td>
                  
                </tr>
              </ng-template>
            </p-table>
          </div>

          <!-- Mobile Card Layout -->
          <div class="block md:hidden flex flex-column gap-3 p-4">
            @for (notif of store.notifications(); track notif.id) {
              <div class="mobile-card p-3 animate-fadein" [ngClass]="{'unread': !notif.isRead}">
                
                <!-- Title & Message -->
                <div class="flex items-center justify-between gap-2 mb-2 flex-wrap">
                  <h3 class="text-base font-bold m-0 leading-tight" 
                      [ngClass]="{
                        'text-onas-ui-text-accent font-extrabold': !notif.isRead,
                        'text-dark dark:text-white': notif.isRead
                      }">
                    {{ languageService.isCurrent('ar') ? notif.titleAr : notif.titleFr }}
                  </h3>
                </div>
                
                <p class="text-xs text-onas-text-muted m-0 leading-relaxed mb-3 text-truncate-2">
                  {{ languageService.isCurrent('ar') ? notif.messageAr : notif.messageFr }}
                </p>

                <!-- Demande Info -->
                @if (notif.numeroDemande) {
                  <div class="text-xs text-onas-text-muted mb-2 flex align-items-center gap-1">
                    <span class="font-bold">{{ 'notifications.request_number' | translate }} :</span>
                    <span class="font-bold bg-gray-100 dark:bg-gray-800 text-gray-700 dark:text-gray-300 px-2 py-0.5 border-round">
                      {{ notif.numeroDemande }}
                    </span>
                  </div>
                }

                <!-- Date -->
                <div class="text-xs text-onas-text-muted mb-2 flex align-items-center gap-1">
                  <i class="pi pi-calendar"></i>
                  {{ formatPageDate(notif) }}
                </div>

                <!-- Compact Actions Bottom -->
                <div class="flex flex-column gap-2">
                  @if (hasNotificationAction(notif)) {
                    <button pButton 
                            [label]="getActionButtonLabel(notif)" 
                            [icon]="getActionButtonIcon(notif)" 
                            class="p-button-outlined p-button-sm font-bold w-full"
                            (click)="onActionClick(notif)">
                    </button>
                  }
                </div>

              </div>
            }
          </div>

          <!-- Standard Centered Bottom Paginator -->
          <div class="p-4 border-t border-onas-border-card flex justify-content-center bg-onas-bg-soft/10 w-full">
            <p-paginator [first]="(store.page() - 1) * store.pageSize()" 
                         [rows]="store.pageSize()" 
                         [totalRecords]="store.filteredTotal()" 
                         [rowsPerPageOptions]="[5, 10, 20]"
                         [appendTo]="'body'"
                         (onPageChange)="onPageChange($event)"
                         styleClass="border-none bg-transparent py-0 onas-notifications-paginator">
            </p-paginator>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .page-content {
      min-height: calc(100vh - 220px);
    }

    ::ng-deep .onas-notifications-table {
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
        padding: 1.25rem 1rem !important;
        border: none;
      }
      
      .p-datatable-tbody > tr {
        background-color: var(--surface-card);
        transition: background-color 0.2s;
        border-bottom: 1px solid var(--surface-border);
        
        &:nth-child(even) {
          background-color: rgba(0, 0, 0, 0.01);
        }
        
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
          padding-top: 1.25rem !important;
          padding-bottom: 1.25rem !important;
          padding-left: 1rem !important;
          padding-right: 1rem !important;
          border: none;
          vertical-align: middle !important;
        }
      }
    }

    ::ng-deep .onas-notifications-paginator {
      display: flex !important;
      justify-content: center !important;
      align-items: center !important;
      width: 100% !important;
    }

    .mobile-card {
      border: 1px solid var(--surface-border);
      border-radius: 12px;
      background-color: var(--surface-card);
      box-shadow: 0 2px 8px rgba(0, 0, 0, 0.01);
      transition: transform 0.2s, box-shadow 0.2s;
      border-inline-start: 4px solid transparent;

      &.unread {
        background-color: rgba(59, 130, 246, 0.02);
        border-inline-start: 4px solid var(--primary-color);
      }

      &:hover {
        transform: translateY(-1px);
        box-shadow: 0 4px 12px rgba(0, 0, 0, 0.04);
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
export class NotificationsBranchementComponent implements OnInit {
  store = inject(UnifiedNotificationStore);
  languageService = inject(LanguageService);
  router = inject(Router);
  translate = inject(TranslateService);

  ngOnInit() {
    this.store.loadNotifications();
  }

  applyFilter(filter: 'all' | 'unread' | 'actions') {
    this.store.setFilter(filter);
  }

  markAsRead(id: string) {
    this.store.markAsRead(id);
  }

  markAllAsRead() {
    this.store.markAllAsRead();
  }

  onPageChange(event: any) {
    const page = event.page + 1;
    const pageSize = event.rows;
    if (this.store.pageSize() !== pageSize) {
      this.store.setPageSize(pageSize);
    } else {
      this.store.setPage(page);
    }
  }

  onActionClick(notif: UnifiedNotification) {
    this.markAsRead(notif.id);
    const action = getNotificationAction(notif);
    if (action.hasAction && action.route.length > 0) {
      this.router.navigate(action.route, { queryParams: action.queryParams });
    }
  }

  hasNotificationAction(notif: UnifiedNotification): boolean {
    return getNotificationAction(notif).hasAction;
  }

  isActionRequired(notif: UnifiedNotification): boolean {
    if (notif.actionType === 'UPLOAD_COMPLEMENTARY_DOCUMENTS') {
      return !notif.complementSubmitted;
    }
    return notif.actionType === 'PAY_QUOTE' ||
      notif.actionType === 'UPLOAD_ROAD_AUTHORIZATION' ||
      notif.actionType === 'SIGN_PAYMENT_COMMITMENT';
  }

  getCategoryBgClass(eventType: string): string {
    const category = getNotificationCategory(eventType);
    switch (category) {
      case 'SUCCESS':
        return 'bg-green-50 text-green-600 dark:bg-green-950/20 dark:text-green-400';
      case 'ACTION_REQUIRED':
        return 'bg-red-50 text-red-600 dark:bg-red-950/20 dark:text-red-400';
      case 'WARNING':
        return 'bg-orange-50 text-orange-600 dark:bg-orange-950/20 dark:text-orange-400';
      case 'ERROR':
        return 'bg-red-100 text-red-700 dark:bg-red-950/30 dark:text-red-400';
      case 'PAYMENT':
        return 'bg-blue-50 text-blue-600 dark:bg-blue-950/20 dark:text-blue-400';
      case 'INFORMATION':
      default:
        return 'bg-blue-50 text-blue-500 dark:bg-blue-950/10 dark:text-blue-400';
    }
  }

  getCategoryIcon(eventType: string): string {
    const category = getNotificationCategory(eventType);
    switch (category) {
      case 'SUCCESS':
        return 'pi-check-circle';
      case 'ACTION_REQUIRED':
        return 'pi-exclamation-circle';
      case 'WARNING':
        return 'pi-exclamation-triangle';
      case 'ERROR':
        return 'pi-times-circle';
      case 'PAYMENT':
        return 'pi-credit-card';
      case 'INFORMATION':
      default:
        return 'pi-info-circle';
    }
  }

  getActionButtonLabel(notif: UnifiedNotification): string {
    const action = getNotificationAction(notif);
    return this.translate.instant(action.labelKey);
  }

  getActionButtonIcon(notif: UnifiedNotification): string {
    const action = getNotificationAction(notif);
    return action.icon;
  }

  formatPageDate(notif: any): string {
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

  formatReadDate(dateString: string | undefined): string {
    if (!dateString) return '';
    const date = new Date(dateString);
    if (isNaN(date.getTime())) return dateString;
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
}
