import { Component, OnInit, OnDestroy, signal, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, FormControl, ReactiveFormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule, TableLazyLoadEvent } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { Subject, Subscription } from 'rxjs';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { DocumentAdminService, DocumentReadDto, DocumentSearchRequest, DocumentAuditDto, DocumentIntegrityResultDto, DocumentIntegritySummaryDto } from '../../core/services/document-admin.service';
import { LanguageService } from '../../core/services/language.service';

@Component({
  selector: 'app-pieces-jointes',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    TranslateModule,
    TableModule,
    TagModule,
    ButtonModule,
    InputTextModule,
    TooltipModule,
    DialogModule,
    SelectModule,
    DatePickerModule,
    PageHeaderComponent,
    EmptyStateComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen" [dir]="isAr() ? 'rtl' : 'ltr'">
      <app-page-header 
        [title]="'piecesJointesPage.title' | translate" 
        [subtitle]="'piecesJointesPage.subtitle' | translate" />

      <!-- Global Integrity Summary Section -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm animate-fadein">
        <div class="flex flex-col sm:flex-row justify-between items-start sm:items-center gap-4 mb-4">
          <div class="flex items-center gap-3">
            <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
              <i class="pi pi-shield text-sm"></i>
            </div>
            <div class="flex flex-col">
              <h2 class="text-xs font-bold text-onas-text-title leading-tight">Synthèse d'intégrité globale</h2>
              <p class="text-[10px] text-onas-text-muted">Statistiques et contrôles de cohérence du stockage physique</p>
            </div>
          </div>
          <div class="flex gap-2 w-full sm:w-auto justify-end">
            <p-button icon="pi pi-sync" [text]="true" severity="secondary" (onClick)="loadIntegritySummary()" pTooltip="Actualiser les statistiques" styleClass="rounded-xl w-10 h-10"></p-button>
            <p-button label="Lancer un scan" icon="pi pi-play" [disabled]="scanStatus() === 'RUNNING'" severity="warn" (onClick)="triggerIntegrityScan()" styleClass="rounded-xl font-bold text-xs"></p-button>
          </div>
        </div>

        <!-- Scan Progress Banner -->
        <div *ngIf="scanStatus() === 'RUNNING'" class="mb-4 p-3 bg-blue-50 border border-blue-200 text-blue-800 rounded-xl flex items-center justify-between text-xs animate-fadein">
          <div class="flex items-center gap-2">
            <i class="pi pi-spin pi-spinner"></i>
            <span>Scan d'intégrité en cours... (Documents vérifiés : {{ checkedDocsCount() }})</span>
          </div>
          <span class="font-bold text-[10px] uppercase">En cours</span>
        </div>

        <div class="grid grid-cols-2 sm:grid-cols-3 lg:grid-cols-6 gap-4">
          <div class="bg-onas-ui-hover p-4 rounded-xl border border-onas-border-card flex flex-col gap-1">
            <span class="text-[9px] text-onas-text-muted font-bold uppercase">Total documents</span>
            <span class="text-base font-black text-onas-text-title">{{ integritySummary()?.totalDocuments ?? 0 }}</span>
          </div>
          <div class="bg-onas-ui-hover p-4 rounded-xl border border-onas-border-card flex flex-col gap-1">
            <span class="text-[9px] text-onas-text-muted font-bold uppercase">Actifs</span>
            <span class="text-base font-black text-green-600">{{ integritySummary()?.active ?? 0 }}</span>
          </div>
          <div class="bg-onas-ui-hover p-4 rounded-xl border border-onas-border-card flex flex-col gap-1">
            <span class="text-[9px] text-onas-text-muted font-bold uppercase">Archivés</span>
            <span class="text-base font-black text-blue-600">{{ integritySummary()?.archived ?? 0 }}</span>
          </div>
          <div class="bg-onas-ui-hover p-4 rounded-xl border border-onas-border-card flex flex-col gap-1">
            <span class="text-[9px] text-onas-text-muted font-bold uppercase">Supprimés</span>
            <span class="text-base font-black text-red-400">{{ integritySummary()?.softDeleted ?? 0 }}</span>
          </div>
          <div class="bg-onas-ui-hover p-4 rounded-xl border border-onas-border-card flex flex-col gap-1">
            <span class="text-[9px] text-onas-text-muted font-bold uppercase">Fichiers manquants</span>
            <span class="text-base font-black text-red-600">{{ integritySummary()?.missingFiles ?? 0 }}</span>
          </div>
          <div class="bg-onas-ui-hover p-4 rounded-xl border border-onas-border-card flex flex-col gap-1">
            <span class="text-[9px] text-onas-text-muted font-bold uppercase">Fichiers orphelins</span>
            <span class="text-base font-black text-orange-600">{{ integritySummary()?.orphanFiles ?? 0 }}</span>
          </div>
        </div>
        <div class="text-[9px] text-onas-text-muted mt-2 text-right" *ngIf="integritySummary()?.lastCheckUtc">
          Dernier scan effectué le : {{ integritySummary()?.lastCheckUtc | date:'dd/MM/yyyy HH:mm:ss' }}
        </div>
      </div>

      <!-- Government-style Search Panel -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm transition-all duration-300 hover:shadow-md animate-fadein">
        <div class="flex items-center gap-3 mb-6 text-start">
          <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
            <i class="pi pi-search text-sm"></i>
          </div>
          <div class="flex flex-col">
            <h2 class="text-xs font-bold text-onas-text-title leading-tight">{{ 'piecesJointesPage.searchTitle' | translate }}</h2>
            <p class="text-[10px] text-onas-text-muted font-medium">{{ 'piecesJointesPage.searchSubtitle' | translate }}</p>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          <!-- Nom du fichier -->
          <div class="flex flex-col gap-2">
            <label for="search_filename" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.lblFileName' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-file"></i>
              <input 
                id="search_filename"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.fileName" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'piecesJointesPage.lblFileName' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Citoyen -->
          <div class="flex flex-col gap-2">
            <label for="search_citizen" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.lblCitizen' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-user"></i>
              <input 
                id="search_citizen"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.citizenId" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'piecesJointesPage.lblCitizen' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- N° dossier -->
          <div class="flex flex-col gap-2">
            <label for="search_dossier" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.lblDossier' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-hashtag"></i>
              <input 
                id="search_dossier"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.numeroDossier" 
                (keydown.enter)="triggerSearch()" 
                [placeholder]="'piecesJointesPage.lblDossier' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Module -->
          <div class="flex flex-col gap-2">
            <label for="search_module" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.lblModule' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-folder"></i>
              <p-select
                id="search_module"
                [options]="moduleOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.module"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey | translate }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Type document -->
          <div class="flex flex-col gap-2">
            <label for="search_doc_type" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.lblDocType' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-cog"></i>
              <p-select
                id="search_doc_type"
                [options]="docTypeOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.documentType"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey | translate }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Statut -->
          <div class="flex flex-col gap-2">
            <label for="search_status" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.lblStatus' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-verified"></i>
              <p-select
                id="search_status"
                [options]="statusOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.status"
                appendTo="body"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey | translate }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey | translate }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Date de dépôt (DatePicker Range) -->
          <div class="flex flex-col gap-2 lg:col-span-3">
            <label for="search_date_depot" class="text-[11px] font-bold text-onas-text-title">{{ 'piecesJointesPage.colDate' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <p-datepicker
                id="search_date_depot"
                [formControl]="dateRangeControl"
                selectionMode="range"
                [readonlyInput]="true"
                [showIcon]="true"
                [showButtonBar]="true"
                appendTo="body"
                dateFormat="dd/mm/yy"
                class="w-full"
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body datepicker-custom"
                [placeholder]="'piecesJointesPage.colDate' | translate"
              ></p-datepicker>
            </div>
          </div>
        </div>

        <!-- Action Buttons Row -->
        <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-6 w-full">
          <p-button 
            [label]="'piecesJointesPage.btnReset' | translate" 
            icon="pi pi-refresh" 
            severity="secondary" 
            [text]="true"
            [disabled]="loading()"
            (onClick)="reset()"
            styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-all duration-300 hover:bg-onas-ui-hover w-full sm:w-auto">
          </p-button>
          <p-button 
            [label]="'piecesJointesPage.btnSearch' | translate" 
            icon="pi pi-search" 
            severity="primary" 
            [raised]="true"
            [disabled]="loading()"
            (onClick)="triggerSearch()"
            styleClass="rounded-xl font-bold text-xs px-8 py-3 transition-all duration-300 hover:shadow-md w-full sm:w-auto">
          </p-button>
        </div>
      </div>

      <!-- Data Table Card -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg animate-fadein">
        <p-table 
          [value]="documents()" 
          [lazy]="true"
          (onLazyLoad)="onLazyLoad($event)"
          [paginator]="true"
          [rows]="criteria.pageSize"
          [totalRecords]="totalRecords()"
          [loading]="loading()"
          [rowsPerPageOptions]="[10, 20, 50]"
          [paginatorDropdownAppendTo]="'body'"
          styleClass="p-datatable-lg p-datatable-striped border-0">
          <ng-template pTemplate="header">
            <tr class="border-b border-onas-border-subtle/50">
              <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'piecesJointesPage.colFile' | translate }}</th>
              <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'piecesJointesPage.colCitizen' | translate }}</th>
              <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'piecesJointesPage.colRef' | translate }}</th>
              <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'piecesJointesPage.colSize' | translate }}</th>
              <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'piecesJointesPage.colDate' | translate }}</th>
              <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'piecesJointesPage.colStatus' | translate }}</th>
              <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider" style="width: 280px">{{ 'piecesJointesPage.colActions' | translate }}</th>
            </tr>
          </ng-template>
          <ng-template pTemplate="body" let-file>
            <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
              <td class="text-sm font-bold text-onas-text-title py-5 px-8">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'piecesJointesPage.colFile' | translate }}</span>
                <div class="flex items-center gap-4">
                  <div class="w-10 h-10 rounded-xl bg-onas-ui-hover flex items-center justify-center">
                    <i [class]="getFileIcon(file.extension)" class="text-onas-ui-text-accent text-sm"></i>
                  </div>
                  <div class="flex flex-col">
                    <span class="font-black text-onas-text-title text-sm leading-tight">{{ file.originalFileName }}</span>
                    <span class="text-[9px] text-onas-text-muted uppercase font-bold tracking-wider">{{ file.extension }}</span>
                  </div>
                </div>
              </td>
              <td class="text-sm font-semibold text-onas-text-body py-5 px-8">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'piecesJointesPage.colCitizen' | translate }}</span>
                {{ file.citizenId || '-' }}
              </td>
              <td class="text-sm text-onas-text-body py-5 px-8 font-black text-onas-primary">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest">{{ 'piecesJointesPage.colRef' | translate }}</span>
                {{ file.numeroDossier || '-' }}
              </td>
              <td class="text-xs text-onas-text-body py-5 px-8 text-center font-medium">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'piecesJointesPage.colSize' | translate }}</span>
                {{ formatBytes(file.size) }}
              </td>
              <td class="text-xs text-onas-text-muted py-5 px-8 text-center font-medium">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'piecesJointesPage.colDate' | translate }}</span>
                {{ file.uploadedAtUtc | date:'dd/MM/yyyy HH:mm' }}
              </td>
              <td class="py-5 px-8 text-center">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'piecesJointesPage.colStatus' | translate }}</span>
                <p-tag [severity]="getSeverity(file.status)" [value]="getStatusLabel(file.status)" styleClass="rounded-full px-3 py-1 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
              </td>
              <td class="text-center py-5 px-8">
                <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'piecesJointesPage.colActions' | translate }}</span>
                <div class="flex justify-center gap-1.5">
                  <p-button icon="pi pi-info-circle" [text]="true" severity="info" [pTooltip]="'piecesJointesPage.actionDetails' | translate" (onClick)="showDetailsDialog(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                  <p-button icon="pi pi-eye" [text]="true" severity="secondary" [disabled]="!file.canPreview || file.status === 'FILE_MISSING'" [pTooltip]="'piecesJointesPage.actionView' | translate" (onClick)="viewDocument(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                  <p-button icon="pi pi-download" [text]="true" severity="secondary" [disabled]="!file.canDownload || file.status === 'FILE_MISSING'" [pTooltip]="'piecesJointesPage.actionDownload' | translate" (onClick)="downloadDocument(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                  <p-button icon="pi pi-shield" [text]="true" severity="secondary" pTooltip="Vérifier l'intégrité" (onClick)="checkIntegrity(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                  
                  <!-- Administrative Actions (Central Only) -->
                  <ng-container *ngIf="file.source === 'CENTRAL'">
                    <p-button icon="pi pi-box" *ngIf="file.status === 'ACTIVE'" [text]="true" severity="warn" pTooltip="Archiver le document" (onClick)="confirmArchive(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                    <p-button icon="pi pi-refresh" *ngIf="file.status === 'ARCHIVED' || file.status === 'SOFT_DELETED'" [text]="true" severity="success" pTooltip="Restaurer le document" (onClick)="confirmRestore(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                    <p-button icon="pi pi-trash" *ngIf="file.status === 'ACTIVE' || file.status === 'ARCHIVED'" [text]="true" severity="danger" pTooltip="Supprimer le document" (onClick)="confirmSoftDelete(file)" styleClass="rounded-xl w-8 h-8 p-0"></p-button>
                  </ng-container>
                </div>
              </td>
            </tr>
          </ng-template>
          <ng-template pTemplate="emptymessage">
            <tr>
              <td colspan="7" class="p-0">
                <app-empty-state 
                  [title]="'piecesJointesPage.noDocFound' | translate" 
                  description="Aucune pièce jointe ne correspond aux critères." 
                  icon="pi pi-file">
                </app-empty-state>
              </td>
            </tr>
          </ng-template>
        </p-table>
      </div>

      <!-- Detail Dialog with Audit Tab -->
      <p-dialog 
        [header]="'piecesJointesPage.detailTitle' | translate" 
        [(visible)]="displayDetails" 
        [modal]="true" 
        [style]="{width: '500px'}" 
        [draggable]="false" 
        [resizable]="false"
        styleClass="rounded-2xl overflow-hidden shadow-lg border border-onas-border-card bg-onas-bg-card text-onas-text-title animate-fadein">
        <div class="flex flex-col gap-4 p-4" *ngIf="selectedDoc()">
          
          <!-- Custom tabs toggle -->
          <div class="flex border-b border-onas-border-subtle mb-4">
            <button class="flex-1 py-2 text-xs font-bold text-center border-b-2 transition-all" 
              [class.border-onas-primary]="activeTab === 'details'" 
              [class.text-onas-primary]="activeTab === 'details'" 
              [class.border-transparent]="activeTab !== 'details'" 
              (click)="activeTab = 'details'">Détails</button>
            <button class="flex-1 py-2 text-xs font-bold text-center border-b-2 transition-all" 
              [class.border-onas-primary]="activeTab === 'audit'" 
              [class.text-onas-primary]="activeTab === 'audit'" 
              [class.border-transparent]="activeTab !== 'audit'" 
              (click)="activeTab = 'audit'; loadAuditLogs()">Historique & Audit</button>
          </div>

          <!-- Details Content -->
          <ng-container *ngIf="activeTab === 'details'">
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailName' | translate }} :</span>
              <span class="col-span-2 text-xs font-black truncate">{{ selectedDoc()?.originalFileName }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailModule' | translate }} :</span>
              <span class="col-span-2 text-xs font-black">{{ selectedDoc()?.module }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailType' | translate }} :</span>
              <span class="col-span-2 text-xs font-black">{{ selectedDoc()?.documentType || '-' }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailDossier' | translate }} :</span>
              <span class="col-span-2 text-xs font-black text-onas-primary">{{ selectedDoc()?.numeroDossier || '-' }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailCitizen' | translate }} :</span>
              <span class="col-span-2 text-xs font-black">{{ selectedDoc()?.citizenId || '-' }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailDate' | translate }} :</span>
              <span class="col-span-2 text-xs font-black">{{ selectedDoc()?.uploadedAtUtc | date:'dd/MM/yyyy HH:mm' }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailSize' | translate }} :</span>
              <span class="col-span-2 text-xs font-black">{{ formatBytes(selectedDoc()?.size ?? 0) }}</span>
            </div>
            <div class="grid grid-cols-3 gap-2 border-b border-onas-border-subtle/40 pb-2">
              <span class="font-bold text-onas-text-muted text-xs">{{ 'piecesJointesPage.detailStatus' | translate }} :</span>
              <p-tag [severity]="getSeverity(selectedDoc()?.status ?? '')" [value]="getStatusLabel(selectedDoc()?.status ?? '')" styleClass="rounded-full px-2 py-0.5 text-[10px]"></p-tag>
            </div>
            <!-- Technical Details Section -->
            <div class="mt-4 p-3 bg-onas-ui-hover rounded-xl border border-onas-border-card animate-fadein">
              <h4 class="text-[10px] uppercase font-bold text-onas-text-muted tracking-wider mb-2">Détails techniques (Admin)</h4>
              <div class="grid grid-cols-3 gap-1">
                <span class="text-[10px] font-bold text-onas-text-muted">{{ 'piecesJointesPage.detailSource' | translate }} :</span>
                <span class="col-span-2 text-[10px] font-mono font-black">{{ selectedDoc()?.source }}</span>
              </div>
              <div class="grid grid-cols-3 gap-1 mt-1">
                <span class="text-[10px] font-bold text-onas-text-muted">Document ID :</span>
                <span class="col-span-2 text-[10px] font-mono font-black select-all truncate">{{ selectedDoc()?.id }}</span>
              </div>
            </div>
          </ng-container>

          <!-- Audit Content -->
          <ng-container *ngIf="activeTab === 'audit'">
            <div class="flex flex-col gap-3 max-h-[350px] overflow-y-auto pr-1">
              <div *ngIf="auditLoading()" class="flex justify-center p-6">
                <i class="pi pi-spin pi-spinner text-onas-ui-text-accent text-2xl"></i>
              </div>
              <div *ngIf="!auditLoading() && auditLogs().length === 0" class="text-center text-xs text-onas-text-muted p-6">
                Aucun événement d'audit enregistré.
              </div>
              <div *ngIf="!auditLoading() && auditLogs().length > 0" class="flex flex-col gap-2">
                <div *ngFor="let audit of auditLogs()" class="p-3 bg-onas-ui-hover rounded-xl border border-onas-border-card text-xs flex flex-col gap-1 animate-fadein">
                  <div class="flex justify-between items-center">
                    <span class="font-bold text-onas-primary uppercase tracking-wider text-[10px]">{{ audit.action }}</span>
                    <span class="text-[9px] text-onas-text-muted">{{ audit.dateUtc | date:'dd/MM/yyyy HH:mm' }}</span>
                  </div>
                  <div class="text-[10px] text-onas-text-body font-semibold">Par : {{ audit.user }}</div>
                  <div class="text-[10px] text-onas-text-body italic" *ngIf="audit.reason">Motif : {{ audit.reason }}</div>
                  <div class="text-[9px] text-onas-text-muted flex items-center gap-1.5" *ngIf="audit.oldStatus || audit.newStatus">
                    <span>{{ audit.oldStatus || 'NONE' }}</span>
                    <i class="pi pi-arrow-right text-[8px]"></i>
                    <span>{{ audit.newStatus || 'NONE' }}</span>
                  </div>
                </div>
              </div>
            </div>
          </ng-container>

        </div>
      </p-dialog>

      <!-- Single Integrity Dialog -->
      <p-dialog 
        header="Vérification d'intégrité" 
        [(visible)]="displayIntegrityDialog" 
        [modal]="true" 
        [style]="{width: '450px'}" 
        [draggable]="false" 
        [resizable]="false"
        styleClass="rounded-2xl overflow-hidden shadow-lg border border-onas-border-card bg-onas-bg-card animate-fadein">
        <div class="flex flex-col gap-4 p-4" *ngIf="integrityResult()">
          <div class="flex items-center gap-3 mb-2">
            <i class="pi pi-shield text-3xl" [class.text-green-500]="integrityResult()?.exists" [class.text-red-500]="!integrityResult()?.exists"></i>
            <div class="flex flex-col">
              <span class="text-xs font-bold text-onas-text-title">Statut : {{ integrityResult()?.status }}</span>
              <span class="text-[9px] text-onas-text-muted">Vérifié le : {{ integrityResult()?.checkedAtUtc | date:'dd/MM/yyyy HH:mm:ss' }}</span>
            </div>
          </div>
          <div class="flex flex-col gap-2">
            <div class="flex justify-between items-center border-b border-onas-border-subtle/40 pb-2">
              <span class="text-xs text-onas-text-muted font-medium">Présence fichier physique :</span>
              <p-tag [severity]="integrityResult()?.exists ? 'success' : 'danger'" [value]="integrityResult()?.exists ? 'Présent' : 'Absent'" styleClass="rounded-full text-[9px] font-bold uppercase px-2"></p-tag>
            </div>
            <div class="flex justify-between items-center border-b border-onas-border-subtle/40 pb-2">
              <span class="text-xs text-onas-text-muted font-medium">Taille correspondante :</span>
              <p-tag [severity]="integrityResult()?.sizeMatches ? 'success' : 'danger'" [value]="integrityResult()?.sizeMatches ? 'Valide' : 'Invalide'" styleClass="rounded-full text-[9px] font-bold uppercase px-2"></p-tag>
            </div>
            <div class="flex justify-between items-center border-b border-onas-border-subtle/40 pb-2">
              <span class="text-xs text-onas-text-muted font-medium">Empreinte SHA-256 :</span>
              <p-tag [severity]="!integrityResult()?.hashAvailable ? 'secondary' : (integrityResult()?.hashMatches ? 'success' : 'danger')" 
                     [value]="!integrityResult()?.hashAvailable ? 'Non disponible' : (integrityResult()?.hashMatches ? 'Correspondance OK' : 'Différence détectée')" styleClass="rounded-full text-[9px] font-bold uppercase px-2"></p-tag>
            </div>
          </div>
          <div class="flex justify-end mt-4">
            <p-button label="Fermer" (onClick)="displayIntegrityDialog = false" styleClass="rounded-xl"></p-button>
          </div>
        </div>
      </p-dialog>

      <!-- Confirmation dialog for Actions -->
      <p-dialog 
        [header]="confirmTitle" 
        [(visible)]="displayConfirmDialog" 
        [modal]="true" 
        [style]="{width: '450px'}" 
        [draggable]="false" 
        [resizable]="false"
        styleClass="rounded-2xl overflow-hidden shadow-lg border border-onas-border-card bg-onas-bg-card animate-fadein">
        <div class="flex flex-col gap-4 p-4">
          <p class="text-xs font-semibold text-onas-text-body leading-relaxed">{{ confirmMessage }}</p>
          <div class="flex flex-col gap-1.5" *ngIf="confirmNeedsReason">
            <label class="text-[10px] font-bold text-onas-text-muted uppercase tracking-wider">Motif / Raison (obligatoire) :</label>
            <input 
              pInputText 
              type="text" 
              [(ngModel)]="confirmReason" 
              placeholder="Saisir la raison..." 
              class="w-full rounded-xl border border-onas-border-card py-2.5 px-3 text-xs outline-none focus:border-onas-ui-text-accent" />
          </div>
          <div class="flex justify-end gap-2 mt-4">
            <p-button label="Annuler" severity="secondary" (onClick)="displayConfirmDialog = false" styleClass="rounded-xl text-xs"></p-button>
            <p-button label="Confirmer" severity="danger" [disabled]="confirmNeedsReason && !confirmReason.trim()" (onClick)="executeConfirmedAction()" styleClass="rounded-xl text-xs font-bold"></p-button>
          </div>
        </div>
      </p-dialog>

      <!-- Preview Dialog -->
      <p-dialog 
        [header]="'piecesJointesPage.previewTitle' | translate" 
        [(visible)]="displayPreview" 
        [modal]="true" 
        [style]="{width: '800px', 'max-width': '95vw'}" 
        [draggable]="false" 
        [resizable]="false"
        (onHide)="onClosePreview()"
        styleClass="rounded-2xl overflow-hidden shadow-lg border border-onas-border-card bg-onas-bg-card animate-fadein">
        <div class="flex flex-col items-center justify-center p-4 min-h-[300px]">
          <!-- Loading state -->
          <div *ngIf="previewLoading()" class="flex flex-col items-center justify-center gap-3 animate-fadein">
            <i class="pi pi-spin pi-spinner text-onas-ui-text-accent text-3xl"></i>
            <span class="text-xs text-onas-text-muted font-bold">{{ 'piecesJointesPage.loading' | translate }}</span>
          </div>

          <!-- Safe resource content -->
          <ng-container *ngIf="!previewLoading() && safePreviewUrl()">
            <iframe 
              *ngIf="selectedDoc()?.extension === '.pdf'" 
              [src]="safePreviewUrl()" 
              class="w-full h-[60vh] border-0 rounded-xl animate-fadein"
              allow="fullscreen"></iframe>

            <img 
              *ngIf="selectedDoc()?.extension !== '.pdf'" 
              [src]="safePreviewUrl()" 
              class="max-w-full max-h-[60vh] object-contain rounded-xl shadow animate-fadein" />
          </ng-container>
        </div>
      </p-dialog>
    </div>
  `,
  styles: [`
    :host ::ng-deep .p-datatable-thead th {
      background-color: var(--onas-bg-card-hover, rgba(0, 0, 0, 0.02)) !important;
      color: var(--onas-text-title, #2c3e50);
      border-bottom: 2px solid var(--onas-border-card, #e2e8f0);
    }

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
    
    /* LTR Logic */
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
    
    /* RTL Logic */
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
  `]
})
export class PiecesJointesComponent implements OnInit, OnDestroy {
  private readonly documentAdminService = inject(DocumentAdminService);
  private readonly translate = inject(TranslateService);
  private readonly sanitizer = inject(DomSanitizer);
  private readonly languageService = inject(LanguageService);

  // States
  readonly documents = signal<DocumentReadDto[]>([]);
  readonly totalRecords = signal<number>(0);
  readonly loading = signal<boolean>(false);
  readonly previewLoading = signal<boolean>(false);

  // Dialogs & Tabs
  displayDetails = false;
  displayPreview = false;
  activeTab: 'details' | 'audit' = 'details';
  readonly auditLogs = signal<DocumentAuditDto[]>([]);
  readonly auditLoading = signal<boolean>(false);

  readonly selectedDoc = signal<DocumentReadDto | null>(null);

  // Single Integrity Dialog
  displayIntegrityDialog = false;
  readonly integrityResult = signal<DocumentIntegrityResultDto | null>(null);

  // Global Integrity Scan States
  readonly integritySummary = signal<DocumentIntegritySummaryDto | null>(null);
  readonly scanStatus = signal<string>('IDLE');
  readonly checkedDocsCount = signal<number>(0);
  private scanPollingInterval: any = null;

  // Confirm Actions
  displayConfirmDialog = false;
  confirmTitle = '';
  confirmMessage = '';
  confirmNeedsReason = false;
  confirmReason = '';
  confirmActionType: 'ARCHIVE' | 'SOFT_DELETE' | 'RESTORE' | null = null;

  // Preview Object URL
  private rawPreviewUrl: string | null = null;
  readonly safePreviewUrl = signal<SafeResourceUrl | null>(null);

  // Search and Criteria Form
  dateRangeControl = new FormControl<[Date | null, Date | null]>([null, null]);

  searchForm = {
    fileName: '',
    citizenId: '',
    numeroDossier: '',
    module: 'ALL',
    documentType: 'ALL',
    status: 'ALL'
  };

  readonly criteria: DocumentSearchRequest = {
    page: 1,
    pageSize: 10
  };

  // Dropdown options
  readonly moduleOptions = [
    { labelKey: 'piecesJointesPage.lblAllModules', value: 'ALL' },
    { labelKey: 'piecesJointesPage.lblBranchement', value: 'BRANCHEMENT' },
    { labelKey: 'piecesJointesPage.lblCommunication', value: 'COMMUNICATION' },
    { labelKey: 'piecesJointesPage.lblPaiement', value: 'PAIEMENT' }
  ];

  readonly statusOptions = [
    { labelKey: 'piecesJointesPage.statusAll', value: 'ALL' },
    { labelKey: 'piecesJointesPage.statusActive', value: 'ACTIVE' },
    { labelKey: 'piecesJointesPage.statusArchived', value: 'ARCHIVED' },
    { labelKey: 'piecesJointesPage.statusDeleted', value: 'SOFT_DELETED' },
    { labelKey: 'piecesJointesPage.statusFileMissing', value: 'FILE_MISSING' }
  ];

  readonly docTypeOptions = [
    { labelKey: 'piecesJointesPage.docTypes.all', value: 'ALL' },
    { labelKey: 'piecesJointesPage.docTypes.cin', value: 'CIN' },
    { labelKey: 'piecesJointesPage.docTypes.sonede', value: 'SONEDE' },
    { labelKey: 'piecesJointesPage.docTypes.autorisation', value: 'AUTORISATION' },
    { labelKey: 'piecesJointesPage.docTypes.plan', value: 'PLAN' },
    { labelKey: 'piecesJointesPage.docTypes.registre', value: 'REGISTRE' },
    { labelKey: 'piecesJointesPage.docTypes.cahier', value: 'CAHIER' },
    { labelKey: 'piecesJointesPage.docTypes.autre', value: 'AUTRE' }
  ];

  ngOnInit() {
    this.loadIntegritySummary();
    this.checkScanStatusOnLoad();
  }

  ngOnDestroy() {
    this.onClosePreview();
    if (this.scanPollingInterval) {
      clearInterval(this.scanPollingInterval);
    }
  }

  isAr(): boolean {
    return this.languageService.currentLang() === 'ar';
  }

  onLazyLoad(event: TableLazyLoadEvent) {
    const first = event.first ?? 0;
    const rows = event.rows ?? 10;
    const page = Math.floor(first / rows) + 1;
    const pageSize = rows;

    this.criteria.page = page;
    this.criteria.pageSize = pageSize;

    this.loadDocuments();
  }

  triggerSearch() {
    this.criteria.page = 1;
    this.loadDocuments();
  }

  loadDocuments() {
    this.loading.set(true);

    const query: DocumentSearchRequest = {
      page: this.criteria.page,
      pageSize: this.criteria.pageSize
    };

    if (this.searchForm.fileName) {
      query.search = this.searchForm.fileName.trim();
    }
    if (this.searchForm.citizenId) {
      query.citizenId = this.searchForm.citizenId.trim();
    }
    if (this.searchForm.numeroDossier) {
      query.numeroDossier = this.searchForm.numeroDossier.trim();
    }
    if (this.searchForm.module !== 'ALL') {
      query.module = this.searchForm.module;
    }
    if (this.searchForm.documentType !== 'ALL') {
      query.documentType = this.searchForm.documentType;
    }
    if (this.searchForm.status !== 'ALL') {
      query.status = this.searchForm.status;
    }

    const range = this.dateRangeControl.value;
    if (range) {
      if (range[0]) {
        query.fromDate = this.formatDate(range[0]);
      }
      if (range[1]) {
        query.toDate = this.formatDate(range[1]);
      }
    }

    this.documentAdminService.searchDocuments(query).subscribe({
      next: (res) => {
        this.documents.set(res.items || []);
        this.totalRecords.set(res.totalCount || 0);
        this.loading.set(false);
      },
      error: (err) => {
        console.error('Error loading documents', err);
        this.loading.set(false);
      }
    });
  }

  private formatDate(date: Date): string {
    const year = date.getFullYear();
    const month = String(date.getMonth() + 1).padStart(2, '0');
    const day = String(date.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  reset() {
    this.searchForm.fileName = '';
    this.searchForm.citizenId = '';
    this.searchForm.numeroDossier = '';
    this.searchForm.module = 'ALL';
    this.searchForm.documentType = 'ALL';
    this.searchForm.status = 'ALL';
    this.dateRangeControl.setValue([null, null]);
    this.triggerSearch();
  }

  showDetailsDialog(doc: DocumentReadDto) {
    this.selectedDoc.set(doc);
    this.activeTab = 'details';
    this.auditLogs.set([]);
    this.displayDetails = true;
  }

  viewDocument(doc: DocumentReadDto) {
    this.selectedDoc.set(doc);
    this.displayPreview = true;
    this.previewLoading.set(true);

    this.documentAdminService.previewDocument(doc.id).subscribe({
      next: (blob) => {
        this.rawPreviewUrl = URL.createObjectURL(blob);
        this.safePreviewUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.rawPreviewUrl));
        this.previewLoading.set(false);
      },
      error: (err) => {
        console.error('Error fetching preview blob', err);
        this.previewLoading.set(false);
        this.displayPreview = false;
      }
    });
  }

  onClosePreview() {
    if (this.rawPreviewUrl) {
      URL.revokeObjectURL(this.rawPreviewUrl);
      this.rawPreviewUrl = null;
    }
    this.safePreviewUrl.set(null);
  }

  downloadDocument(doc: DocumentReadDto) {
    this.documentAdminService.downloadDocument(doc.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const a = document.createElement('a');
        a.href = url;
        a.download = doc.originalFileName;
        document.body.appendChild(a);
        a.click();
        document.body.removeChild(a);
        URL.revokeObjectURL(url);
      },
      error: (err) => {
        console.error('Error downloading document blob', err);
      }
    });
  }

  // Integrity checks
  loadIntegritySummary() {
    this.documentAdminService.getIntegritySummary().subscribe({
      next: (summary) => {
        this.integritySummary.set(summary);
      },
      error: (err) => {
        console.error('Error loading integrity summary', err);
      }
    });
  }

  triggerIntegrityScan() {
    this.documentAdminService.startIntegrityScan().subscribe({
      next: () => {
        this.scanStatus.set('RUNNING');
        this.startScanPolling();
      },
      error: (err) => {
        console.error('Error starting integrity scan', err);
      }
    });
  }

  private checkScanStatusOnLoad() {
    this.documentAdminService.getIntegrityScanStatus().subscribe({
      next: (statusDto) => {
        this.scanStatus.set(statusDto.status);
        this.checkedDocsCount.set(statusDto.checkedDocuments);
        if (statusDto.status === 'RUNNING') {
          this.startScanPolling();
        }
      }
    });
  }

  private startScanPolling() {
    if (this.scanPollingInterval) {
      clearInterval(this.scanPollingInterval);
    }
    this.scanPollingInterval = setInterval(() => {
      this.documentAdminService.getIntegrityScanStatus().subscribe({
        next: (statusDto) => {
          this.scanStatus.set(statusDto.status);
          this.checkedDocsCount.set(statusDto.checkedDocuments);
          if (statusDto.status !== 'RUNNING') {
            clearInterval(this.scanPollingInterval);
            this.scanPollingInterval = null;
            this.loadIntegritySummary();
            this.loadDocuments();
          }
        },
        error: () => {
          clearInterval(this.scanPollingInterval);
          this.scanPollingInterval = null;
        }
      });
    }, 3000);
  }

  checkIntegrity(doc: DocumentReadDto) {
    this.selectedDoc.set(doc);
    this.documentAdminService.checkDocumentIntegrity(doc.id).subscribe({
      next: (res) => {
        this.integrityResult.set(res);
        this.displayIntegrityDialog = true;
        this.loadDocuments();
      },
      error: (err) => {
        console.error('Error checking integrity', err);
      }
    });
  }

  loadAuditLogs() {
    const doc = this.selectedDoc();
    if (!doc) return;

    this.auditLoading.set(true);
    this.documentAdminService.getDocumentAuditLogs(doc.id, 1, 100).subscribe({
      next: (res) => {
        this.auditLogs.set(res.items || []);
        this.auditLoading.set(false);
      },
      error: (err) => {
        console.error('Error loading audit logs', err);
        this.auditLoading.set(false);
      }
    });
  }

  // Administrative Actions Dialog Triggers
  confirmArchive(doc: DocumentReadDto) {
    this.selectedDoc.set(doc);
    this.confirmTitle = 'Archiver le document';
    this.confirmMessage = `Êtes-vous sûr de vouloir archiver le document "${doc.originalFileName}" ? Cette action modifiera son statut en ARCHIVED mais ne supprimera pas le fichier physique.`;
    this.confirmNeedsReason = true;
    this.confirmReason = '';
    this.confirmActionType = 'ARCHIVE';
    this.displayConfirmDialog = true;
  }

  confirmRestore(doc: DocumentReadDto) {
    this.selectedDoc.set(doc);
    this.confirmTitle = 'Restaurer le document';
    this.confirmMessage = `Êtes-vous sûr de vouloir restaurer le document "${doc.originalFileName}" ? Son statut repassera en actif.`;
    this.confirmNeedsReason = false;
    this.confirmReason = '';
    this.confirmActionType = 'RESTORE';
    this.displayConfirmDialog = true;
  }

  confirmSoftDelete(doc: DocumentReadDto) {
    this.selectedDoc.set(doc);
    this.confirmTitle = 'Supprimer le document';
    this.confirmMessage = `Êtes-vous sûr de vouloir supprimer le document "${doc.originalFileName}" ? Cette opération est une suppression logique (statut SOFT_DELETED) ; le fichier physique restera présent sur le serveur.`;
    this.confirmNeedsReason = true;
    this.confirmReason = '';
    this.confirmActionType = 'SOFT_DELETE';
    this.displayConfirmDialog = true;
  }

  executeConfirmedAction() {
    const doc = this.selectedDoc();
    if (!doc || !this.confirmActionType) return;

    const action = this.confirmActionType;
    this.displayConfirmDialog = false;

    if (action === 'ARCHIVE') {
      this.documentAdminService.archiveDocument(doc.id, this.confirmReason).subscribe({
        next: () => {
          this.loadDocuments();
          this.loadIntegritySummary();
        },
        error: (err) => console.error('Error archiving document', err)
      });
    } else if (action === 'RESTORE') {
      this.documentAdminService.restoreDocument(doc.id).subscribe({
        next: () => {
          this.loadDocuments();
          this.loadIntegritySummary();
        },
        error: (err) => console.error('Error restoring document', err)
      });
    } else if (action === 'SOFT_DELETE') {
      this.documentAdminService.softDeleteDocument(doc.id, this.confirmReason).subscribe({
        next: () => {
          this.loadDocuments();
          this.loadIntegritySummary();
        },
        error: (err) => console.error('Error soft deleting document', err)
      });
    }
  }

  getFileIcon(ext: string): string {
    const cleanExt = ext ? ext.replace('.', '').toLowerCase() : '';
    switch (cleanExt) {
      case 'pdf':
        return 'pi pi-file-pdf text-red-500';
      case 'png':
      case 'jpg':
      case 'jpeg':
      case 'gif':
        return 'pi pi-image text-green-500';
      default:
        return 'pi pi-file text-blue-500';
    }
  }

  getSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case 'ACTIVE':
        return 'success';
      case 'FILE_MISSING':
        return 'danger';
      case 'ARCHIVED':
        return 'info';
      case 'SOFT_DELETED':
        return 'danger';
      default:
        return 'warn';
    }
  }

  getStatusLabel(status: string): string {
    switch (status) {
      case 'ACTIVE':
        return this.translate.instant('piecesJointesPage.statusActive');
      case 'FILE_MISSING':
        return this.translate.instant('piecesJointesPage.statusFileMissing');
      case 'ARCHIVED':
        return this.translate.instant('piecesJointesPage.statusArchived');
      case 'SOFT_DELETED':
        return this.translate.instant('piecesJointesPage.statusDeleted');
      default:
        return status;
    }
  }

  formatBytes(bytes: number, decimals = 2): string {
    if (!bytes) return '0 Bytes';
    const k = 1024;
    const dm = decimals < 0 ? 0 : decimals;
    const sizes = ['Bytes', 'KB', 'MB', 'GB', 'TB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(dm)) + ' ' + sizes[i];
  }
}
