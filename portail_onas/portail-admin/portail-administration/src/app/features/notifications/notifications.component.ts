import { Component, OnInit, inject, signal, DestroyRef, ViewChild, ElementRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { SelectModule } from 'primeng/select';
import { DialogModule } from 'primeng/dialog';
import { TextareaModule } from 'primeng/textarea';
import { DatePickerModule } from 'primeng/datepicker';
import { AutoCompleteModule } from 'primeng/autocomplete';
import { MessageService, ConfirmationService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { CommunicationService } from '../../core/services/communication.service';
import { CommunicationCreateDialogComponent } from './components/communication-create-dialog.component';
import { AdminBranchementService } from '../../core/services/branchement.service';
import { LanguageService } from '../../core/services/language.service';
import { LoaderStore } from '../../core/ui/loader.store';
import { AuthStore } from '../../core/auth/auth.store';
import { 
  CommunicationListItem, 
  CommunicationSearchRequest, 
  CommunicationType, 
  CommunicationStatus, 
  CommunicationThread,
  CommunicationMessage
} from '../../core/models/communication.model';
import { formatDateForApi } from '../../core/utils/date.utils';

@Component({
  selector: 'app-notifications',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TranslateModule,
    TableModule,
    TagModule,
    ButtonModule,
    InputTextModule,
    TooltipModule,
    SelectModule,
    DialogModule,
    TextareaModule,
    DatePickerModule,
    AutoCompleteModule,
    PageHeaderComponent,
    EmptyStateComponent,
    CommunicationCreateDialogComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
      
      <!-- Page Header -->
      <app-page-header 
        [title]="'communications.title' | translate" 
        [subtitle]="'communications.subtitle' | translate">
        <div actions class="flex items-center gap-3 w-full sm:w-auto">
          
          <!-- Answers pending badge -->
          <div 
            *ngIf="waitingRepliesCount() > 0"
            class="flex items-center gap-2 px-4 py-2 bg-amber-500/10 border border-amber-500/20 rounded-xl text-amber-600 dark:text-amber-400 text-xs font-black uppercase tracking-wider animate-pulse">
            <i class="pi pi-exclamation-circle"></i>
            <span>{{ 'communications.waitingReplies' | translate }}: {{ waitingRepliesCount() }}</span>
          </div>

          <p-button 
            [label]="'communications.new' | translate" 
            icon="pi pi-plus" 
            severity="primary" 
            [raised]="true"
            (onClick)="openNewDialog()"
            styleClass="rounded-xl font-bold px-5 py-2.5 text-xs w-full sm:w-auto">
          </p-button>
        </div>
      </app-page-header>

      <!-- Advanced Search Filter Panel (Density matched to Agent list) -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-5 shadow-sm transition-all duration-300 hover:shadow-md animate-fadein">
        <div class="flex items-center gap-3 mb-4">
          <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
            <i class="pi pi-search text-sm"></i>
          </div>
          <div class="flex flex-col">
            <h2 class="text-xs font-bold text-onas-text-title leading-tight">{{ 'communications.searchGrid' | translate }}</h2>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 xl:grid-cols-4 gap-4">
          <!-- Sujet -->
          <div class="flex flex-col gap-2">
            <label for="filter_subject" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.subject' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-bookmark"></i>
              <input 
                id="filter_subject"
                pInputText 
                type="text" 
                [(ngModel)]="filters.subject" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'communications.subject' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Citoyen -->
          <div class="flex flex-col gap-2">
            <label for="filter_citizen" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.citizen' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-user"></i>
              <input 
                id="filter_citizen"
                pInputText 
                type="text" 
                [(ngModel)]="filters.citizen" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'communications.citizen' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Référence dossier -->
          <div class="flex flex-col gap-2">
            <label for="filter_ref" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.reference' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-hashtag"></i>
              <input 
                id="filter_ref"
                pInputText 
                type="text" 
                [(ngModel)]="filters.reference" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'communications.reference' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Type -->
          <div class="flex flex-col gap-2">
            <label for="filter_type" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.type' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-info-circle"></i>
              <p-select
                id="filter_type"
                [options]="typeOptions"
                optionLabel="label"
                optionValue="value"
                [(ngModel)]="filters.type"
                class="onas-search-input"
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selected>
                  <div class="mt-1">{{ selected ? (selected.label | translate) : '' }}</div>
                </ng-template>
                <ng-template pTemplate="item" let-opt>
                  {{ opt.label | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Statut -->
          <div class="flex flex-col gap-2">
            <label for="filter_status" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.status' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-check-square"></i>
              <p-select
                id="filter_status"
                [options]="statusOptions"
                optionLabel="label"
                optionValue="value"
                [(ngModel)]="filters.status"
                class="onas-search-input"
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selected>
                  <div class="mt-1">{{ selected ? (selected.label | translate) : '' }}</div>
                </ng-template>
                <ng-template pTemplate="item" let-opt>
                  {{ opt.label | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Date Début -->
          <div class="flex flex-col gap-2">
            <label for="filter_date_from" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.search.startDate' | translate }}</label>
            <p-datepicker 
              id="filter_date_from"
              [(ngModel)]="dateFromVal" 
              [maxDate]="dateToVal || null"
              dateFormat="dd/mm/yy"
              [showIcon]="true"
              [showButtonBar]="true"
              appendTo="body"
              [placeholder]="'communications.search.datePlaceholder' | translate"
              styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body datepicker-custom"
              class="w-full"
            ></p-datepicker>
          </div>

          <!-- Date Fin -->
          <div class="flex flex-col gap-2">
            <label for="filter_date_to" class="text-[11px] font-bold text-onas-text-title">{{ 'communications.search.endDate' | translate }}</label>
            <p-datepicker 
              id="filter_date_to"
              [(ngModel)]="dateToVal" 
              [minDate]="dateFromVal || null"
              dateFormat="dd/mm/yy"
              [showIcon]="true"
              [showButtonBar]="true"
              appendTo="body"
              [placeholder]="'communications.search.datePlaceholder' | translate"
              styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body datepicker-custom"
              class="w-full"
            ></p-datepicker>
          </div>

          <!-- Empty balancer grid space on xl -->
          <div class="hidden xl:block"></div>
        </div>

        <!-- Buttons -->
        <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-4 border-t border-onas-border-subtle/30 mt-4 w-full">
          <p-button 
            [label]="'communications.search.reset' | translate" 
            icon="pi pi-refresh" 
            severity="secondary" 
            [text]="true"
            [disabled]="loading()"
            (onClick)="resetFilters()"
            styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-all duration-300 hover:bg-onas-ui-hover w-full sm:w-auto">
          </p-button>
          <p-button 
            [label]="'communications.search.search' | translate" 
            icon="pi pi-search" 
            severity="primary" 
            [raised]="true"
            [disabled]="loading()"
            (onClick)="triggerSearch()"
            styleClass="rounded-xl font-bold text-xs px-8 py-3 transition-all duration-300 hover:shadow-md w-full sm:w-auto">
          </p-button>
        </div>
      </div>

      <!-- Threads Data Table -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg animate-fadein">
        <div class="overflow-x-auto w-full">
          <p-table 
            [value]="threads()" 
            [lazy]="true"
            (onLazyLoad)="loadLazy($event)"
            [paginator]="true"
            [rows]="10"
            [rowsPerPageOptions]="[5, 10, 20, 50]"
            [totalRecords]="totalRecords()"
            [loading]="loading()"
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-lg p-datatable-striped border-0">
            
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50">
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'communications.subject' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'communications.citizen' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'communications.reference' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-center">{{ 'communications.type' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-center">{{ 'communications.status' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-center">{{ 'communications.lastActivity' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-center" style="width: 150px">{{ 'communications.actions' | translate }}</th>
              </tr>
            </ng-template>

            <ng-template pTemplate="body" let-item>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                <td class="py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'communications.subject' | translate }}</span>
                  <div class="flex items-center gap-3">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
                      <i class="pi pi-bell text-xs"></i>
                    </div>
                    <div class="flex flex-col gap-0.5 max-w-[280px] md:max-w-md">
                      <span class="font-black text-onas-text-title text-sm leading-tight">{{ item.subject }}</span>
                      <span class="text-xs text-onas-text-muted font-medium truncate block">{{ item.lastMessageBody }}</span>
                    </div>
                  </div>
                </td>

                <td class="py-5 px-8 text-start text-xs font-semibold text-onas-text-body">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'communications.citizen' | translate }}</span>
                  <div class="flex flex-col">
                    <span class="font-bold text-onas-text-title text-xs">{{ item.citizenDisplayName }}</span>
                    <span class="text-[10px] text-onas-text-muted">{{ item.citizenLogin }}</span>
                  </div>
                </td>

                <td class="py-5 px-8 text-start text-xs font-semibold text-onas-text-body">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'communications.reference' | translate }}</span>
                  <span class="px-2.5 py-1 bg-onas-ui-hover rounded-lg text-xs font-bold text-onas-text-title border border-onas-border-subtle/50">{{ item.targetReference }}</span>
                </td>

                <td class="py-5 px-8 text-center">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'communications.type' | translate }}</span>
                  <span class="px-3 py-1 bg-onas-ui-bg-pill rounded-full text-[10px] font-black text-onas-ui-text-accent uppercase tracking-wider">
                    {{ 'communications.type.' + item.type | translate }}
                  </span>
                </td>

                <td class="py-5 px-8 text-center">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'communications.status' | translate }}</span>
                  <p-tag 
                    [severity]="getStatusSeverity(item.status)" 
                    [value]="'communications.status.' + item.status | translate" 
                    [styleClass]="getStatusStyleClass(item.status)">
                  </p-tag>
                </td>

                <td class="py-5 px-8 text-center text-xs text-onas-text-muted font-medium">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'communications.lastActivity' | translate }}</span>
                  {{ item.updatedAtUtc | date:'dd/MM/yyyy HH:mm' }}
                </td>

                <td class="py-5 px-8 text-center">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'communications.actions' | translate }}</span>
                  <div class="flex justify-center gap-1.5">
                    
                    <!-- Consulter -->
                    <p-button 
                      icon="pi pi-eye" 
                      [text]="true" 
                      severity="secondary" 
                      [pTooltip]="'communications.view' | translate" 
                      (onClick)="viewThread(item.id)"
                      styleClass="rounded-xl w-9 h-9 p-0 hover:bg-onas-ui-hover">
                    </p-button>

                    <!-- Clôturer (Only if not closed) -->
                    <p-button 
                      *ngIf="item.status !== 'CLOSED'"
                      icon="pi pi-check-circle" 
                      [text]="true" 
                      severity="danger" 
                      [pTooltip]="'communications.close' | translate" 
                      (onClick)="closeThread(item.id)"
                      styleClass="rounded-xl w-9 h-9 p-0 hover:bg-rose-500/10">
                    </p-button>
                  </div>
                </td>
              </tr>
            </ng-template>

            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="7" class="p-0">
                  <app-empty-state 
                    [title]="'communications.noData' | translate" 
                    [description]="'communications.noDataDesc' | translate" 
                    icon="pi pi-bell">
                  </app-empty-state>
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>
      </div>
    </div>

    <!-- Create Thread Dialog -->
    <app-communication-create-dialog
      [(visible)]="createDialogVisible"
      (created)="triggerSearch(); loadStats()"
    ></app-communication-create-dialog>

    <!-- Edit Dialog (Before Read) -->
    <p-dialog 
      [(visible)]="editDialogVisible" 
      [header]="'communications.editNotificationTitle' | translate" 
      [modal]="true" 
      [style]="{width: '90vw', maxWidth: '600px'}"
      styleClass="rounded-2xl border border-onas-border-card"
      contentStyleClass="p-6 bg-onas-bg-card">
      
      <div class="flex flex-col gap-4">
        <div class="flex flex-col gap-2">
          <label class="text-[11px] font-bold text-onas-text-title">{{ 'communications.subject' | translate }} *</label>
          <input 
            pInputText
            type="text"
            [(ngModel)]="editForm.subject"
            maxlength="200"
            class="rounded-xl border border-onas-border-card px-4 py-2.5 text-xs font-semibold text-onas-text-body bg-onas-bg-card w-full"
          />
        </div>

        <div class="flex flex-col gap-2">
          <label class="text-[11px] font-bold text-onas-text-title">{{ 'communications.message' | translate }} *</label>
          <textarea 
            pTextarea
            [rows]="5"
            [(ngModel)]="editForm.message"
            maxlength="2000"
            class="rounded-xl border border-onas-border-card p-4 text-xs font-semibold text-onas-text-body bg-onas-bg-card w-full resize-none"
          ></textarea>
        </div>
      </div>

      <ng-template pTemplate="footer">
        <div class="flex justify-end gap-3 w-full border-t border-onas-border-subtle/30 pt-4">
          <p-button 
            [label]="'communications.cancel' | translate" 
            severity="secondary" 
            [text]="true"
            (onClick)="editDialogVisible = false"
            styleClass="rounded-xl font-bold text-xs px-6 py-2.5">
          </p-button>
          <p-button 
            [label]="'communications.save' | translate" 
            severity="primary" 
            [raised]="true"
            [disabled]="!editForm.subject || !editForm.message"
            (onClick)="saveEdit()"
            styleClass="rounded-xl font-bold text-xs px-8 py-2.5">
          </p-button>
        </div>
      </ng-template>
    </p-dialog>

    <!-- Detail Thread & Timeline Dialog -->
    <p-dialog 
      [(visible)]="threadDialogVisible" 
      [modal]="true" 
      [showHeader]="false"
      [style]="{width: '950px', maxWidth: '95vw', height: '80vh', maxHeight: '760px'}"
      styleClass="rounded-2xl border border-onas-border-card shadow-xl overflow-hidden"
      contentStyleClass="p-0 bg-onas-bg-card flex flex-col h-full overflow-hidden">
      
      <div *ngIf="activeThread" class="flex flex-col h-full w-full overflow-hidden">
        
        <!-- A. HEADER COMPACT -->
        <div class="px-6 py-4 bg-onas-ui-hover/30 border-b border-onas-border-subtle flex flex-col gap-1.5 shrink-0 relative">
          <!-- Top row: Title, Actions & Close button -->
          <div class="flex items-start justify-between gap-4">
            <div class="flex flex-col gap-0.5">
              <h2 class="text-base font-black text-onas-text-title leading-tight">
                {{ 'communications.conversation.title' | translate }}
              </h2>
              <div class="flex flex-wrap items-center gap-x-2 gap-y-1 text-xs font-semibold text-onas-text-muted">
                <span class="text-onas-text-title font-bold dir-ltr select-all">{{ activeThread.targetReference }}</span>
                <span class="w-1.5 h-1.5 rounded-full bg-onas-border-subtle"></span>
                <span class="text-onas-text-title font-bold">{{ activeThread.citizenDisplayName }}</span>
                <span class="w-1.5 h-1.5 rounded-full bg-onas-border-subtle"></span>
                <span class="bg-onas-ui-hover px-2 py-0.5 rounded text-[11px] font-medium text-onas-text-body">
                  {{ 'communications.conversation.subject' | translate }}: <strong class="text-onas-text-title">{{ activeThread.subject }}</strong>
                </span>
              </div>
            </div>

            <!-- Actions and Dialog Close -->
            <div class="flex items-center gap-3 shrink-0">
              <!-- Clôturer l'échange (secondary position, header action) -->
              <p-button 
                *ngIf="activeThread.status !== 'CLOSED'"
                [label]="'communications.conversation.close' | translate" 
                icon="pi pi-check-circle"
                severity="danger" 
                [text]="true"
                (onClick)="closeThread(activeThread.id)"
                styleClass="rounded-xl font-bold text-[11px] px-3 py-1.5 hover:bg-rose-500/10 transition-colors">
              </p-button>

              <!-- Dialog Dismiss -->
              <p-button 
                icon="pi pi-times" 
                [text]="true" 
                styleClass="rounded-xl w-8 h-8 text-onas-text-muted hover:bg-onas-ui-hover flex items-center justify-center"
                (onClick)="threadDialogVisible = false">
              </p-button>
            </div>
          </div>

          <!-- Bottom row: Creation Metadata & Badges -->
          <div class="flex flex-wrap items-center justify-between gap-2 mt-1 pt-1.5 border-t border-onas-border-subtle/30">
            <!-- Creation details -->
            <span class="text-[10px] text-onas-text-muted">
              {{ 'communications.conversation.createdBy' | translate }} <strong class="font-black text-onas-text-body">{{ activeThread.createdByDisplayName || activeThread.createdByLogin }}</strong> {{ 'communications.conversation.createdAt' | translate }} {{ activeThread.createdAtUtc | date:'dd/MM/yyyy HH:mm' }}
            </span>

            <!-- Badges -->
            <div class="flex gap-2">
              <!-- Type badge -->
              <span class="px-2.5 py-0.5 bg-onas-ui-bg-pill rounded-full text-[10px] font-black text-onas-ui-text-accent uppercase tracking-wider">
                {{ 'communications.type.' + activeThread.type | translate }}
              </span>
              <!-- Status tag -->
              <p-tag 
                [severity]="getStatusSeverity(activeThread.status)" 
                [value]="'communications.status.' + activeThread.status | translate" 
                [styleClass]="getStatusStyleClass(activeThread.status)">
              </p-tag>
            </div>
          </div>
        </div>

        <!-- B. RESPONDED STATE SUBTLE BANNER -->
        <div *ngIf="activeThread.status === 'RESPONDED'" class="px-6 py-2 bg-amber-500/10 border-b border-amber-500/20 flex items-center gap-2 text-xs font-bold text-amber-700 dark:text-amber-400 shrink-0">
          <i class="pi pi-bell animate-bounce text-sm"></i>
          <span>{{ 'communications.conversation.newCitizenReply' | translate }}</span>
        </div>

        <!-- C. ZONE CONVERSATION (Scrollable) -->
        <div 
          #scrollContainer
          class="flex-1 overflow-y-auto px-6 py-6 flex flex-col gap-4 bg-slate-50/50 dark:bg-zinc-900/10"
          style="direction: ltr;">
          
          <div 
            *ngFor="let msg of activeThread.messages; let i = index" 
            [class.items-end]="msg.senderType === 'AGENT'"
            [class.items-start]="msg.senderType === 'CITIZEN'"
            class="flex flex-col w-full">
            
            <!-- Group Header (Avatar + Name) -->
            <div 
              *ngIf="i === 0 || activeThread.messages[i - 1].senderType !== msg.senderType" 
              [class.justify-end]="msg.senderType === 'AGENT'"
              [class.justify-start]="msg.senderType === 'CITIZEN'"
              class="flex items-center gap-1.5 mb-1 text-[10px] font-bold text-onas-text-muted mt-3">
              
              <!-- Avatar -->
              <div 
                [class.bg-onas-primary/10]="msg.senderType === 'AGENT'"
                [class.text-onas-primary]="msg.senderType === 'AGENT'"
                [class.bg-onas-ui-hover]="msg.senderType === 'CITIZEN'"
                [class.text-onas-text-title]="msg.senderType === 'CITIZEN'"
                class="w-5 h-5 rounded-full flex items-center justify-center font-bold text-[9px] shrink-0 border border-onas-border-subtle/30">
                <i *ngIf="msg.senderType === 'AGENT'" class="pi pi-briefcase text-[9px]"></i>
                <i *ngIf="msg.senderType === 'CITIZEN'" class="pi pi-user text-[9px]"></i>
              </div>
              
              <!-- Sender Name -->
              <span class="text-onas-text-title font-bold">
                <ng-container *ngIf="msg.senderType === 'AGENT'">
                  {{ 'communications.conversation.onas' | translate }} ({{ msg.senderDisplayName || msg.senderLogin }})
                </ng-container>
                <ng-container *ngIf="msg.senderType === 'CITIZEN'">
                  {{ msg.senderDisplayName || activeThread.citizenDisplayName }}
                </ng-container>
              </span>
            </div>

            <!-- Message Bubble -->
            <div 
              [class.bg-onas-primary/5]="msg.senderType === 'AGENT'"
              [class.text-onas-text-title]="msg.senderType === 'AGENT'"
              [class.border-onas-primary/20]="msg.senderType === 'AGENT'"
              [class.bg-onas-bg-card]="msg.senderType === 'CITIZEN'"
              [class.text-onas-text-body]="msg.senderType === 'CITIZEN'"
              [class.border-onas-border-subtle/50]="msg.senderType === 'CITIZEN'"
              class="max-w-[75%] rounded-2xl px-4 py-2.5 text-xs leading-relaxed font-semibold whitespace-pre-line border shadow-2xs relative">
              
              <!-- Message body content -->
              <div dir="auto" class="text-start w-full">
                <ng-container *ngIf="editingMessageId === msg.id; else displayMsg">
                  <div class="flex flex-col gap-2">
                    <textarea 
                      pTextarea
                      [rows]="3"
                      [(ngModel)]="editingMessageText"
                      maxlength="2000"
                      class="w-full text-xs font-semibold text-onas-text-body bg-onas-bg-card border border-onas-border-card rounded-xl p-2 resize-none"
                    ></textarea>
                    <div class="flex gap-2 justify-end">
                      <p-button 
                        [label]="'communications.cancel' | translate" 
                        severity="secondary" 
                        [text]="true"
                        styleClass="rounded-lg text-[10px] font-bold px-2 py-1"
                        (onClick)="cancelEditMessage()">
                      </p-button>
                      <p-button 
                        [label]="'communications.save' | translate" 
                        severity="primary" 
                        [raised]="true"
                        [disabled]="!editingMessageText || !editingMessageText.trim()"
                        styleClass="rounded-lg text-[10px] font-bold px-3 py-1"
                        (onClick)="saveEditMessage(msg)">
                      </p-button>
                    </div>
                  </div>
                </ng-container>
                <ng-template #displayMsg>
                  <div class="flex items-start justify-between gap-4">
                    <span>{{ msg.body }}</span>
                    <button 
                      *ngIf="canEditMessage(msg)"
                      type="button" 
                      class="text-onas-text-muted hover:text-onas-primary transition-colors cursor-pointer self-start -mt-1 -me-2" 
                      (click)="startEditMessage(msg)"
                      [pTooltip]="'communications.edit' | translate"
                      tooltipPosition="top">
                      <i class="pi pi-pencil text-[10px]"></i>
                    </button>
                  </div>
                </ng-template>
              </div>

              <!-- Attachments if any -->
              <div 
                *ngIf="msg.attachments && msg.attachments.length > 0"
                class="mt-2.5 pt-2.5 border-t border-onas-border-subtle/50 flex flex-col gap-1.5">
                <div 
                  *ngFor="let att of msg.attachments"
                  class="flex items-center justify-between gap-4 p-2 rounded-xl bg-onas-bg-card/90 text-xs border border-onas-border-subtle/30 shadow-3xs">
                  <div class="flex items-center gap-2 overflow-hidden">
                    <i class="pi pi-file text-onas-primary text-sm shrink-0"></i>
                    <div class="flex flex-col min-w-0">
                      <span class="font-bold truncate text-[11px] text-onas-text-title">{{ att.fileName }}</span>
                      <span class="text-[9px] text-onas-text-muted">{{ formatFileSize(att.size) }}</span>
                    </div>
                  </div>
                  <div class="flex gap-1 shrink-0">
                    <!-- Consulter button (For PDFs and Images) -->
                    <p-button 
                      *ngIf="isViewable(att.fileName)"
                      icon="pi pi-eye" 
                      [text]="true"
                      [pTooltip]="'communications.conversation.viewAttachment' | translate"
                      (onClick)="viewFile(activeThread.id, att)"
                      styleClass="rounded-lg w-7 h-7 p-0 text-onas-text-title hover:bg-onas-ui-hover">
                    </p-button>
                    <!-- Télécharger button -->
                    <p-button 
                      icon="pi pi-download" 
                      [text]="true"
                      [pTooltip]="'communications.conversation.downloadAttachment' | translate"
                      (onClick)="downloadFile(activeThread.id, att)"
                      styleClass="rounded-lg w-7 h-7 p-0 text-onas-text-title hover:bg-onas-ui-hover">
                    </p-button>
                  </div>
                </div>
              </div>
            </div>

            <!-- Timestamp & Edited flag -->
            <div class="flex items-center gap-1.5 mt-1 mb-2 px-1 select-none">
              <span class="text-[9px] text-onas-text-muted">
                {{ msg.createdAtUtc | date:'dd/MM/yyyy HH:mm' }}
              </span>
              <span *ngIf="msg.isEdited" class="text-[9px] text-onas-text-muted/75 italic">
                • {{ 'communications.conversation.edited' | translate }} {{ msg.editedAtUtc | date:'dd/MM/yyyy HH:mm' }}
              </span>
            </div>
          </div>
        </div>

        <!-- D. COMPOSER FIXE EN BAS / CLOSED PANEL -->
        <!-- Composer: Saisie de réponse -->
        <div 
          *ngIf="activeThread.status !== 'CLOSED'"
          class="p-4 bg-onas-ui-hover/10 border-t border-onas-border-subtle flex flex-col gap-2 shrink-0">
          
          <div class="relative flex flex-col gap-1 w-full bg-onas-bg-card rounded-xl border border-onas-border-card p-3 shadow-3xs">
            <textarea 
              id="reply_area"
              pTextarea
              [rows]="3"
              [autoResize]="true"
              [(ngModel)]="replyText"
              maxlength="2000"
              [placeholder]="'communications.conversation.replyPlaceholder' | translate"
              class="w-full text-xs font-semibold text-onas-text-body bg-transparent border-0 outline-none focus:ring-0 resize-none min-h-[50px] max-h-[120px]"
            ></textarea>
            
            <div class="flex justify-between items-center mt-2 pt-2 border-t border-onas-border-subtle/30">
              <!-- Character counter -->
              <span class="text-[10px] text-onas-text-muted select-none font-bold">
                {{ replyText.length }}/2000
              </span>

              <!-- Send Button -->
              <p-button 
                [label]="'communications.conversation.send' | translate" 
                icon="pi pi-send"
                severity="primary" 
                [raised]="true"
                [disabled]="!replyText || !replyText.trim()"
                (onClick)="sendReply()"
                styleClass="rounded-xl font-bold text-xs px-5 py-2">
              </p-button>
            </div>
          </div>

          <!-- Attachments Limitation Note -->
          <div class="text-[9px] text-onas-text-muted/65 italic select-none text-end mt-0.5 px-1">
            {{ 'communications.conversation.replyLimitationNote' | translate }}
          </div>
        </div>

        <!-- Closed Thread Panel -->
        <div 
          *ngIf="activeThread.status === 'CLOSED'"
          class="p-5 bg-rose-500/5 border-t border-onas-border-subtle text-center shrink-0 flex flex-col items-center justify-center gap-1">
          <div class="flex items-center gap-2 text-rose-600 dark:text-rose-400 text-xs font-black">
            <i class="pi pi-lock text-sm"></i>
            <span>{{ 'communications.conversation.closed' | translate }}</span>
          </div>
          <p class="text-[10px] text-onas-text-muted font-bold">
            {{ 'communications.conversation.closedDescription' | translate }}
          </p>
        </div>
      </div>
    </p-dialog>
  `,
  styles: [`
    /* Premium absolute input wrapper */
    .onas-search-input-wrapper {
      position: relative !important;
      width: 100% !important;
      display: flex !important;
      align-items: center !important;
    }
    
    /* Centralized absolute icon */
    .onas-search-input-wrapper i {
      position: absolute !important;
      top: 50% !important;
      transform: translateY(-50%) !important;
      font-size: 0.875rem !important;
      color: var(--onas-text-muted) !important;
      pointer-events: none !important;
      z-index: 10 !important;
      width: 16px !important;
      height: 16px !important;
      display: flex !important;
      align-items: center !important;
      justify-content: center !important;
    }
    
    /* Custom Input styling to prevent PrimeNG directive overrides */
    .onas-search-input {
      width: 100% !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
      transition: all 0.3s ease-in-out !important;
      outline: none !important;
      height: 42px !important;
    }
    
    /* LTR Logic: Left icon, left padding */
    :host-context([dir="ltr"]) .onas-search-input-wrapper i,
    :host:not([dir="rtl"]) .onas-search-input-wrapper i {
      left: 16px !important;
      right: auto !important;
    }
    
    :host-context([dir="ltr"]) .onas-search-input,
    :host:not([dir="rtl"]) .onas-search-input {
      padding-left: 48px !important;
      padding-right: 16px !important;
    }
    
    /* RTL Logic: Right icon, right padding */
    :host-context([dir="rtl"]) .onas-search-input-wrapper i {
      right: 16px !important;
      left: auto !important;
    }
    
    :host-context([dir="rtl"]) .onas-search-input {
      padding-right: 48px !important;
      padding-left: 16px !important;
    }
    
    .onas-search-input:hover {
      border-color: rgba(148, 163, 184, 0.5) !important;
    }
    
    .onas-search-input:focus {
      border-color: var(--onas-ui-text-accent) !important;
      box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.1) !important;
    }

    /* Datepicker alignment & styling harmony */
    ::ng-deep .p-datepicker {
      width: 100% !important;
    }
    ::ng-deep .p-datepicker input,
    ::ng-deep .p-datepicker-input {
      width: 100% !important;
      height: 42px !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
    }
    
    :host-context([dir="ltr"]) ::ng-deep .p-datepicker input,
    :host:not([dir="rtl"]) ::ng-deep .p-datepicker input,
    :host-context([dir="ltr"]) ::ng-deep .p-datepicker-input,
    :host:not([dir="rtl"]) ::ng-deep .p-datepicker-input {
      padding-left: 1rem !important;
      padding-right: 2.5rem !important;
    }
    
    :host-context([dir="rtl"]) ::ng-deep .p-datepicker input,
    :host-context([dir="rtl"]) ::ng-deep .p-datepicker-input {
      padding-right: 1rem !important;
      padding-left: 2.5rem !important;
    }

    /* Autocomplete styling harmony */
    ::ng-deep .p-autocomplete {
      width: 100% !important;
    }
    ::ng-deep .p-autocomplete input {
      height: 42px !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
      padding: 0 1rem !important;
    }

    /* Spacings and styles overrides for the PrimeNG Paginator container */
    ::ng-deep .p-paginator {
      display: flex !important;
      flex-wrap: wrap !important;
      justify-content: center !important;
      align-items: center !important;
      gap: 0.35rem !important;
      padding: 1.25rem !important;
      background: transparent !important;
      border-top: 1px solid rgba(226, 232, 240, 0.08) !important;
    }

    ::ng-deep .p-paginator-element {
      min-width: 2.25rem !important;
      height: 2.25rem !important;
      border-radius: 0.75rem !important;
      font-weight: 700 !important;
      font-size: 0.75rem !important;
      color: var(--onas-text-body) !important;
      border: 1px solid transparent !important;
      display: inline-flex !important;
      align-items: center !important;
      justify-content: center !important;
      transition: all 0.2s ease-in-out !important;
      background: transparent !important;
    }

    ::ng-deep .p-paginator-element:hover:not(.p-disabled):not(.p-highlight) {
      background: var(--onas-ui-hover) !important;
      border-color: var(--onas-border-card) !important;
      color: var(--onas-ui-text-accent) !important;
    }

    ::ng-deep .p-paginator-page.p-highlight {
      background: var(--onas-primary) !important;
      color: #ffffff !important;
      border-color: var(--onas-primary) !important;
      box-shadow: 0 4px 12px rgba(59, 130, 246, 0.2) !important;
    }

    ::ng-deep .p-paginator-current {
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      color: var(--onas-text-muted) !important;
      margin-inline-end: auto !important;
    }

    ::ng-deep .p-paginator-rpp-select {
      margin-inline-start: auto !important;
      border-radius: 0.75rem !important;
      border-color: var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      font-size: 0.75rem !important;
      color: var(--onas-text-body) !important;
    }

    @media (max-width: 768px) {
      ::ng-deep .p-paginator {
        flex-direction: column !important;
        gap: 1rem !important;
        padding: 1.5rem 1rem !important;
      }
      ::ng-deep .p-paginator-current,
      ::ng-deep .p-paginator-rpp-select {
        margin-inline: 0 !important;
        text-align: center !important;
        width: 100% !important;
        display: flex !important;
        justify-content: center !important;
      }
    }
  `]
})
export class NotificationsComponent implements OnInit {
  private commService = inject(CommunicationService);
  private branchementService = inject(AdminBranchementService);
  private languageService = inject(LanguageService);
  private messageService = inject(MessageService);
  private confirmationService = inject(ConfirmationService);
  private loaderStore = inject(LoaderStore);
  private destroyRef = inject(DestroyRef);
  private translateService = inject(TranslateService);
  private authStore = inject(AuthStore);

  @ViewChild('scrollContainer') private scrollContainer!: ElementRef;

  // Lists & pagination
  readonly threads = signal<CommunicationListItem[]>([]);
  readonly totalRecords = signal<number>(0);
  readonly loading = signal<boolean>(false);
  readonly waitingRepliesCount = signal<number>(0);

  // Filters
  filters = {
    subject: '',
    citizen: '',
    reference: '',
    type: '',
    status: '',
    dateFrom: '',
    dateTo: '',
    page: 1,
    pageSize: 10
  };

  // DatePicker models
  dateFromVal: Date | null = null;
  dateToVal: Date | null = null;

  // Dropdown options
  readonly typeOptions = [
    { label: 'communications.search.all', value: '' },
    { label: 'communications.type.TEXT', value: 'TEXT' },
    { label: 'communications.type.ATTACHMENT', value: 'ATTACHMENT' },
    { label: 'communications.type.PAYMENT', value: 'PAYMENT' }
  ];

  readonly statusOptions = [
    { label: 'communications.search.all', value: '' },
    { label: 'communications.status.SENT', value: 'SENT' },
    { label: 'communications.status.READ', value: 'READ' },
    { label: 'communications.status.RESPONDED', value: 'RESPONDED' },
    { label: 'communications.status.CLOSED', value: 'CLOSED' }
  ];

  readonly targetTypeOptions = [
    { label: 'communications.targetType.BRANCHEMENT', value: 'BRANCHEMENT', disabled: false },
    { label: 'communications.targetType.CONTRACT', value: 'CONTRACT', disabled: true },
    { label: 'communications.targetType.RECLAMATION', value: 'RECLAMATION', disabled: true },
    { label: 'communications.targetType.IDENTITY', value: 'IDENTITY', disabled: true }
  ];

  // Dialog Visibilities
  createDialogVisible = false;
  editDialogVisible = false;
  threadDialogVisible = false;

  editForm = {
    id: '',
    subject: '',
    message: ''
  };

  activeThread: CommunicationThread | null = null;
  replyText = '';
  editingMessageId: string | null = null;
  editingMessageText = '';

  ngOnInit() {
    this.loadStats();
  }

  loadLazy(event: any) {
    this.filters.page = (event.first / event.rows) + 1;
    this.filters.pageSize = event.rows;
    this.loadData();
  }

  loadData() {
    this.loading.set(true);
    
    // Convert date objects to timezone-safe YYYY-MM-DD string
    const req: CommunicationSearchRequest = {
      ...this.filters,
      dateFrom: formatDateForApi(this.dateFromVal),
      dateTo: formatDateForApi(this.dateToVal)
    };

    this.commService.search(req)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loading.set(false))
      )
      .subscribe({
        next: (res) => {
          this.threads.set(res.items || []);
          this.totalRecords.set(res.total || 0);
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: 'Impossible de charger la liste des communications.'
          });
        }
      });
  }

  loadStats() {
    this.commService.search({ page: 1, pageSize: 1, status: 'RESPONDED' })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe(res => {
        this.waitingRepliesCount.set(res.total);
      });
  }

  triggerSearch() {
    this.filters.page = 1;
    this.loadData();
  }

  resetFilters() {
    this.filters = {
      subject: '',
      citizen: '',
      reference: '',
      type: '',
      status: '',
      dateFrom: '',
      dateTo: '',
      page: 1,
      pageSize: 10
    };
    this.dateFromVal = null;
    this.dateToVal = null;
    this.triggerSearch();
  }



  // Permission guards
  canModify(item: CommunicationListItem): boolean {
    return item.status === 'SENT';
  }

  canEditMessage(msg: CommunicationMessage): boolean {
    const currentUserLogin = this.authStore.user()?.login;
    return this.activeThread?.status !== 'CLOSED' && 
           msg.senderType === 'AGENT' && 
           msg.senderLogin === currentUserLogin;
  }

  startEditMessage(msg: CommunicationMessage) {
    this.editingMessageId = msg.id;
    this.editingMessageText = msg.body;
  }

  cancelEditMessage() {
    this.editingMessageId = null;
    this.editingMessageText = '';
  }

  saveEditMessage(msg: CommunicationMessage) {
    if (!this.editingMessageText.trim()) return;

    this.loaderStore.start();
    this.commService.updateMessage(this.activeThread!.id, msg.id, this.editingMessageText.trim())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loaderStore.stop())
      )
      .subscribe({
        next: (updatedMsg) => {
          this.messageService.add({
            severity: 'success',
            summary: this.translateService.instant('communications.success') || 'Succès',
            detail: this.translateService.instant('communications.messageUpdated') || 'Le message a été modifié avec succès.'
          });
          if (this.activeThread) {
            this.activeThread.messages = this.activeThread.messages.map(m => 
              m.id === msg.id ? { ...m, body: updatedMsg.body, isEdited: true, editedAtUtc: updatedMsg.editedAtUtc } : m
            );
          }
          this.cancelEditMessage();
          this.loadData();
        },
        error: (err) => {
          this.messageService.add({
            severity: 'error',
            summary: 'Erreur',
            detail: 'Impossible de modifier le message.'
          });
        }
      });
  }

  getStatusSeverity(status: CommunicationStatus): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case 'SENT':
        return 'info';
      case 'READ':
        return 'secondary' as any;
      case 'RESPONDED':
        return 'warn';
      case 'CLOSED':
        return 'success';
      default:
        return 'info';
    }
  }

  getStatusStyleClass(status: CommunicationStatus): string {
    const base = 'rounded-full px-3 py-1 font-bold uppercase text-[9px] tracking-wider shadow-sm';
    switch (status) {
      case 'SENT':
        return `${base} bg-blue-500/10 text-blue-600 border border-blue-500/20`;
      case 'READ':
        return `${base} bg-slate-500/10 text-slate-600 border border-slate-500/20`;
      case 'RESPONDED':
        return `${base} bg-amber-500 text-white border border-amber-600`;
      case 'CLOSED':
        return `${base} bg-emerald-500/10 text-emerald-600 border border-emerald-500/20`;
      default:
        return base;
    }
  }

  // Create Thread Actions
  openNewDialog() {
    this.createDialogVisible = true;
  }

  // Edit actions
  openEditDialog(item: CommunicationListItem) {
    this.editForm = {
      id: item.id,
      subject: item.subject,
      message: item.lastMessageBody
    };
    this.editDialogVisible = true;
  }

  saveEdit() {
    if (!this.editForm.subject.trim() || !this.editForm.message.trim()) return;

    this.loaderStore.start();
    this.commService.update(this.editForm.id, {
      subject: this.editForm.subject.trim(),
      message: this.editForm.message.trim()
    })
    .pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loaderStore.stop())
    )
    .subscribe({
      next: () => {
        this.editDialogVisible = false;
        this.messageService.add({
          severity: 'success',
          summary: this.translateService.instant('communications.success') || 'Succès',
          detail: this.translateService.instant('communications.successUpdate') || 'La notification a été modifiée avec succès.'
        });
        this.loadData();
      },
      error: (err) => {
        const detail = err?.error?.code === 'COMMUNICATION_ALREADY_READ'
          ? (this.translateService.instant('communications.errorAlreadyRead') || 'Cette notification a déjà été consultée par le citoyen et ne peut plus être modifiée.')
          : (this.translateService.instant('communications.errors.update') || 'Impossible de modifier la notification.');
          
        this.messageService.add({
          severity: 'error',
          summary: this.translateService.instant('communications.error') || 'Erreur',
          detail
        });
      }
    });
  }

  // Consulter actions
  viewThread(id: string) {
    this.loaderStore.start();
    this.commService.getThread(id)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loaderStore.stop())
      )
      .subscribe({
        next: (thread) => {
          this.activeThread = thread;
          this.replyText = '';
          this.threadDialogVisible = true;
          this.loadData();
          this.scrollToBottom();
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: this.translateService.instant('communications.errors.loadThread') || 'Impossible de charger les détails de la conversation.'
          });
        }
      });
  }

  sendReply() {
    if (!this.activeThread || !this.replyText.trim()) return;
    
    this.loaderStore.start();
    this.commService.reply(this.activeThread.id, this.replyText.trim())
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.loaderStore.stop())
      )
      .subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: this.translateService.instant('communications.success') || 'Succès',
            detail: this.translateService.instant('communications.successReply') || 'Votre réponse a été envoyée avec succès.'
          });
          this.viewThread(this.activeThread!.id);
          this.loadStats();
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: this.translateService.instant('communications.errors.sendReply') || 'Impossible d\'envoyer le message.'
          });
        }
      });
  }

  closeThread(id: string) {
    this.confirmationService.confirm({
      message: this.translateService.instant('communications.conversation.closeConfirm') || 'Voulez-vous clôturer cette conversation ? Le citoyen ne pourra plus répondre.',
      header: this.translateService.instant('communications.conversation.closeConfirmHeader') || 'Confirmation de clôture',
      icon: 'pi pi-exclamation-triangle',
      acceptLabel: this.translateService.instant('communications.conversation.closeButton') || 'Clôturer',
      rejectLabel: this.translateService.instant('communications.conversation.cancelButton') || 'Annuler',
      acceptButtonStyleClass: 'p-button-danger rounded-xl text-xs font-bold px-4 py-2',
      rejectButtonStyleClass: 'p-button-secondary p-button-text rounded-xl text-xs font-bold px-4 py-2',
      accept: () => {
        this.loaderStore.start();
        this.commService.close(id)
          .pipe(
            takeUntilDestroyed(this.destroyRef),
            finalize(() => this.loaderStore.stop())
          )
          .subscribe({
            next: () => {
              this.messageService.add({
                severity: 'success',
                summary: this.translateService.instant('communications.success') || 'Succès',
                detail: this.translateService.instant('communications.successClose') || 'La conversation a été clôturée avec succès.'
              });
              this.threadDialogVisible = false;
              this.triggerSearch();
              this.loadStats();
            },
            error: () => {
              this.messageService.add({
                severity: 'error',
                summary: this.translateService.instant('communications.error') || 'Erreur',
                detail: this.translateService.instant('communications.errors.closeThread') || 'Impossible de clôturer la conversation.'
              });
            }
          });
      }
    });
  }

  // Secure Downloader
  downloadFile(threadId: string, attachment: any) {
    this.commService.downloadAttachment(threadId, attachment.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          const blob = res.body;
          if (blob) {
            const url = window.URL.createObjectURL(blob);
            const a = document.createElement('a');
            a.href = url;
            a.download = attachment.fileName;
            document.body.appendChild(a);
            a.click();
            document.body.removeChild(a);
            window.URL.revokeObjectURL(url);
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: this.translateService.instant('communications.errors.download') || 'Le téléchargement a échoué.'
          });
        }
      });
  }

  // Secure View File (Open in a new tab securely using local Object URL)
  viewFile(threadId: string, attachment: any) {
    this.commService.downloadAttachment(threadId, attachment.id)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          const blob = res.body;
          if (blob) {
            const url = window.URL.createObjectURL(blob);
            const newWindow = window.open();
            if (newWindow) {
              newWindow.location.href = url;
            } else {
              // Fallback if popup is blocked
              const a = document.createElement('a');
              a.href = url;
              a.target = '_blank';
              a.click();
            }
            setTimeout(() => window.URL.revokeObjectURL(url), 10000);
          }
        },
        error: () => {
          this.messageService.add({
            severity: 'error',
            summary: this.translateService.instant('communications.error') || 'Erreur',
            detail: this.translateService.instant('communications.errors.viewFile') || 'Impossible de consulter le document.'
          });
        }
      });
  }

  isViewable(fileName: string): boolean {
    if (!fileName) return false;
    const ext = fileName.split('.').pop()?.toLowerCase();
    return ['pdf', 'png', 'jpg', 'jpeg'].includes(ext || '');
  }

  scrollToBottom() {
    setTimeout(() => {
      if (this.scrollContainer && this.scrollContainer.nativeElement) {
        const el = this.scrollContainer.nativeElement;
        el.scrollTop = el.scrollHeight;
      }
    }, 150);
  }

  formatFileSize(bytes: number): string {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'Ko', 'Mo', 'Go'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  }
}
