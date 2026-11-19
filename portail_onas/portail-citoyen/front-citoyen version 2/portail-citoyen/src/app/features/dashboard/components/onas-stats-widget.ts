import { Component, inject, signal, computed } from '@angular/core';
import { CommonModule } from '@angular/common';
import { DashboardStore } from '../../../core/store/dashboard.store';
import { UnifiedNotificationStore } from '../../notifications/store/unified-notification.store';
import { TranslateModule } from '@ngx-translate/core';
import { DialogModule } from 'primeng/dialog';
import { ImpayeesListComponent } from './stats-details/impayees-list.component';
import { NotificationsListComponent } from './stats-details/notifications-list.component';
import { ReclamationsListComponent } from './stats-details/reclamations-list.component';

@Component({
  selector: 'app-onas-stats-widget',
  standalone: true,
  imports: [CommonModule, TranslateModule, DialogModule, ImpayeesListComponent, NotificationsListComponent, ReclamationsListComponent],
  template: `
    <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-4 gap-6 mb-8">
      <!-- Unpaid Bills -->
      <div (click)="showImpayees.set(true)" 
           [class.onas-kpi-alert-pulse]="hasUnpaidInvoices()"
           class="bg-onas-bg-card shadow-sm rounded-2xl p-6 border border-onas-border-card onas-kpi-card onas-glow-red cursor-pointer group">
        <div class="flex justify-between items-start mb-4 text-start">
          <div>
            <span class="block text-onas-text-muted font-bold text-[10px] mb-2 uppercase tracking-widest">
              {{ 'stats.crd-tlt-impaye' | translate }}
            </span>
            <div [class.onas-text-alert-scale]="hasUnpaidInvoices()"
                 class="text-3xl font-black text-onas-text-title tracking-tighter group-hover:text-red-600 transition-colors inline-block origin-left rtl:origin-right">
              {{ store.summary()?.nbreImpayees ?? 0 }}
            </div>
          </div>
          <div class="w-14 h-14 bg-red-50 dark:bg-red-500/10 rounded-2xl flex items-center justify-center shadow-inner group-hover:scale-110 transition-transform">
            <i class="pi pi-wallet text-red-600 dark:text-red-400 text-2xl"></i>
          </div>
        </div>
        <div class="flex items-center text-[10px] text-red-600 dark:text-red-400 font-black uppercase tracking-wider">
           <i class="pi pi-arrow-right me-1.5 transition-transform group-hover:translate-x-1.5 rtl:group-hover:-translate-x-1.5 rtl:rotate-180"></i>
           <span>{{ 'stats.lbl-list-impayees' | translate }}</span>
        </div>
      </div>

      <!-- Notifications -->
      <div (click)="showNotifications.set(true)" class="bg-onas-bg-card shadow-sm rounded-2xl p-6 border border-onas-border-card onas-kpi-card onas-glow-blue cursor-pointer group">
        <div class="flex justify-between items-start mb-4 text-start">
          <div>
            <span class="block text-onas-text-muted font-bold text-[10px] mb-2 uppercase tracking-widest">
              {{ 'stats.crd-tlt-notif' | translate }}
            </span>
            <div class="text-3xl font-black text-onas-text-title tracking-tighter group-hover:text-onas-ui-text-accent transition-colors">
              {{ notificationStore.totalCount() }}
            </div>
          </div>
          <div class="w-14 h-14 bg-onas-ui-hover rounded-2xl flex items-center justify-center shadow-inner group-hover:scale-110 transition-transform">
            <i class="pi pi-bell text-onas-ui-text-accent text-2xl"></i>
          </div>
        </div>
        <div class="flex items-center text-[10px] text-onas-ui-text-accent font-black uppercase tracking-wider">
           <i class="pi pi-arrow-right me-1.5 transition-transform group-hover:translate-x-1.5 rtl:group-hover:-translate-x-1.5 rtl:rotate-180"></i>
           <span>{{ 'stats.lbl-list-notif' | translate }}</span>
        </div>
      </div>

      <!-- Reclamations in Progress -->
      <div (click)="showEnCours.set(true)" class="bg-onas-bg-card shadow-sm rounded-2xl p-6 border border-onas-border-card onas-kpi-card onas-glow-orange cursor-pointer group">
        <div class="flex justify-between items-start mb-4 text-start">
          <div>
            <span class="block text-onas-text-muted font-bold text-[10px] mb-2 uppercase tracking-widest">
              {{ 'stats.crd-tlt-dos-encour' | translate }}
            </span>
            <div class="text-3xl font-black text-onas-text-title tracking-tighter group-hover:text-orange-600 transition-colors">
              {{ store.summary()?.nbreReclamEnCours ?? 0 }}
            </div>
          </div>
          <div class="w-14 h-14 bg-orange-50 dark:bg-orange-500/10 rounded-2xl flex items-center justify-center shadow-inner group-hover:scale-110 transition-transform">
            <i class="pi pi-folder-open text-orange-600 dark:text-orange-400 text-2xl"></i>
          </div>
        </div>
        <div class="flex items-center text-[10px] text-orange-600 dark:text-orange-400 font-black uppercase tracking-wider">
           <i class="pi pi-arrow-right me-1.5 transition-transform group-hover:translate-x-1.5 rtl:group-hover:-translate-x-1.5 rtl:rotate-180"></i>
           <span>{{ 'stats.lbl-list-reclam-encours' | translate }}</span>
        </div>
      </div>

      <!-- Rejected Reclamations -->
      <div (click)="showRejetes.set(true)" class="bg-onas-bg-card shadow-sm rounded-2xl p-6 border border-onas-border-card onas-kpi-card onas-glow-muted cursor-pointer group">
        <div class="flex justify-between items-start mb-4 text-start">
          <div>
            <span class="block text-onas-text-muted font-bold text-[10px] mb-2 uppercase tracking-widest">
              {{ 'stats.crd-tlt-dos-rejeter' | translate }}
            </span>
            <div class="text-3xl font-black text-onas-text-title tracking-tighter group-hover:text-zinc-600 transition-colors">
              {{ store.summary()?.nbreReclamEnAnnul ?? 0 }}
            </div>
          </div>
          <div class="w-14 h-14 bg-onas-bg-soft rounded-2xl flex items-center justify-center shadow-inner group-hover:scale-110 transition-transform">
            <i class="pi pi-times-circle text-onas-text-muted text-2xl"></i>
          </div>
        </div>
        <div class="flex items-center text-[10px] text-onas-text-muted font-black uppercase tracking-wider">
           <i class="pi pi-arrow-right me-1.5 transition-transform group-hover:translate-x-1.5 rtl:group-hover:-translate-x-1.5 rtl:rotate-180"></i>
           <span>{{ 'stats.lbl-list-reclam-rejetees' | translate }}</span>
        </div>
      </div>
    </div>

    <!-- Dialogs -->
    <p-dialog 
      [(visible)]="showImpayees" 
      [header]="'stats.lbl-list-impayees' | translate" 
      [modal]="true" 
      [draggable]="false" 
      [resizable]="false" 
      [style]="{width: '90vw', maxWidth: '900px'}" 
      [breakpoints]="{'960px': '95vw'}"
      appendTo="body"
      styleClass="onas-dashboard-dialog">
      <app-impayees-list />
    </p-dialog>

    <p-dialog 
      [(visible)]="showNotifications" 
      [header]="'stats.lbl-list-notif' | translate" 
      [modal]="true" 
      [draggable]="false" 
      [resizable]="false" 
      [style]="{width: '90vw', maxWidth: '900px'}" 
      [breakpoints]="{'960px': '95vw'}"
      appendTo="body"
      styleClass="onas-dashboard-dialog">
      <app-notifications-list />
    </p-dialog>

    <p-dialog 
      [(visible)]="showEnCours" 
      [header]="'stats.lbl-list-reclam-encours' | translate" 
      [modal]="true" 
      [draggable]="false" 
      [resizable]="false" 
      [style]="{width: '90vw', maxWidth: '900px'}" 
      [breakpoints]="{'960px': '95vw'}"
      appendTo="body"
      styleClass="onas-dashboard-dialog">
      <app-reclamations-list type="encours" />
    </p-dialog>

    <p-dialog 
      [(visible)]="showRejetes" 
      [header]="'stats.lbl-list-reclam-rejetees' | translate" 
      [modal]="true" 
      [draggable]="false" 
      [resizable]="false" 
      [style]="{width: '90vw', maxWidth: '900px'}" 
      [breakpoints]="{'960px': '95vw'}"
      appendTo="body"
      styleClass="onas-dashboard-dialog">
      <app-reclamations-list type="rejetes" />
    </p-dialog>
  `
})
export class OnasStatsWidget {
  protected store = inject(DashboardStore);
  protected notificationStore = inject(UnifiedNotificationStore);
  
  showImpayees = signal(false);
  showNotifications = signal(false);
  showEnCours = signal(false);
  showRejetes = signal(false);

  constructor() {
    this.notificationStore.loadNotifications();
  }

  hasUnpaidInvoices = computed(() => (this.store.summary()?.nbreImpayees ?? 0) > 0);
}
