import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TagModule } from 'primeng/tag';
import { NotificationsStore } from './store/notifications.store';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { SkeletonModule } from 'primeng/skeleton';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    TableModule,
    ButtonModule,
    CardModule,
    TagModule,
    PageHeaderComponent,
    EmptyStateComponent,
    SkeletonModule
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'menu.notifications' | translate" 
        [subtitle]="'stats.lbl-list-notif' | translate">
      </app-page-header>

      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden flex flex-col h-full transition-all hover:shadow-lg">
        <div class="p-6 border-b border-onas-border-card bg-onas-bg-soft/30 flex items-center gap-3">
          <div class="w-10 h-10 bg-onas-ui-hover rounded-xl flex items-center justify-center">
            <i class="pi pi-bell text-onas-ui-text-accent"></i>
          </div>
          <h3 class="text-lg font-black text-onas-text-title tracking-tight">{{ 'stats.lbl-list-notif' | translate }}</h3>
        </div>

        <div class="flex-grow overflow-auto min-h-[400px]">
          @if (store.loading()) {
            <div class="p-6 flex flex-col gap-4">
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
              <p-skeleton width="100%" height="3.5rem" styleClass="rounded-2xl" />
            </div>
          } @else {
            <p-table 
              [value]="store.notificationsList()" 
              [responsiveLayout]="'stack'" 
              [breakpoint]="'960px'"
              [paginator]="true" 
              [rows]="10"
              [paginatorDropdownAppendTo]="'body'"
              styleClass="p-datatable-sm p-datatable-striped border-0">
              <ng-template pTemplate="header">
                <tr class="border-b border-onas-border-subtle/50">
                  <th class="py-5 px-6">{{ 'stats.notification.col-demande' | translate }}</th>
                  <th class="py-5 px-6">{{ 'stats.notification.col-date' | translate }}</th>
                  <th class="py-5 px-6">{{ 'stats.notification.col-message' | translate }}</th>
                  <th class="py-5 px-6">{{ 'stats.notification.col-dos' | translate }}</th>
                  <th class="text-center py-5 px-6">{{ 'stats.notification.col-lu' | translate }}</th>
                </tr>
              </ng-template>
              <ng-template pTemplate="body" let-notif>
                <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                  <td class="text-sm font-black text-onas-text-title py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.notification.col-demande' | translate }}</span>
                    {{ notif.demande }}
                  </td>
                  <td class="text-sm text-onas-text-muted py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.notification.col-date' | translate }}</span>
                    {{ notif.date }}
                  </td>
                  <td class="text-sm text-onas-text-body py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.notification.col-message' | translate }}</span>
                    {{ notif.message }}
                  </td>
                  <td class="text-sm text-onas-text-body py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.notification.col-dos' | translate }}</span>
                    <p-tag [value]="notif.doc" severity="info" styleClass="rounded-lg text-[10px]"></p-tag>
                  </td>
                  <td class="text-center py-4 px-6">
                    <span class="p-column-title font-bold uppercase text-[10px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'stats.notification.col-lu' | translate }}</span>
                    @if (notif.lu === 'OUI') {
                      <i class="pi pi-check-circle text-green-500" pTooltip="Lu"></i>
                    } @else {
                      <i class="pi pi-circle text-onas-text-muted-alt opacity-30" pTooltip="Non lu"></i>
                    }
                  </td>
                </tr>
              </ng-template>
              <ng-template pTemplate="emptymessage">
                <tr>
                  <td colspan="5" class="p-0">
                    <app-empty-state 
                      [title]="'lbl_no_data' | translate" 
                      [description]="'dashboard.error' | translate" 
                      icon="pi pi-bell-slash" />
                  </td>
                </tr>
              </ng-template>
            </p-table>
          }
        </div>
      </div>
    </div>
  `
})
export class NotificationsComponent implements OnInit {
  protected store = inject(NotificationsStore);

  ngOnInit() {
    this.store.loadNotifications();
  }
}
