import { Component, OnInit, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { SelectModule } from 'primeng/select';
import { MessageService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { AdministrateurService } from '../../core/services/administrateur.service';

@Component({
  selector: 'app-administrateurs',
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
    PageHeaderComponent,
    EmptyStateComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1600px] mx-auto min-h-screen">
      <app-page-header 
        [title]="'admin.title' | translate" 
        [subtitle]="('admin.subtitle' | translate) + (administrateurs().length > 0 ? ' (' + administrateurs().length + ' ' + ('admin.found_suffix' | translate) + ')' : '')">
        <div actions class="flex items-center gap-3 w-full sm:w-auto">
          <p-button 
            [label]="'admin.btn_export' | translate" 
            icon="pi pi-download" 
            [text]="true"
            severity="secondary" 
            (onClick)="exportCSV()"
            [disabled]="administrateurs().length === 0"
            styleClass="rounded-xl font-bold px-4 py-2 text-xs w-full sm:w-auto">
          </p-button>
        </div>
      </app-page-header>

      <!-- Premium Government-style Search Panel -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm transition-all duration-300 hover:shadow-md animate-fadein">
        <div class="flex items-center gap-3 mb-6">
          <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
            <i class="pi pi-search text-sm"></i>
          </div>
          <div class="flex flex-col">
            <h2 class="text-xs font-bold text-onas-text-title leading-tight">{{ 'admin.search_title' | translate }}</h2>
            <p class="text-[10px] text-onas-text-muted font-medium">{{ 'admin.search_desc' | translate }}</p>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          <!-- E-mail / Login -->
          <div class="flex flex-col gap-2">
            <label for="search_login" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.email' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-user"></i>
              <input 
                id="search_login"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.login" 
                (keydown.enter)="search()" 
                [placeholder]="'admin.email' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Nom Complet -->
          <div class="flex flex-col gap-2">
            <label for="search_name" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.name' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-id-card"></i>
              <input 
                id="search_name"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.name" 
                (keydown.enter)="search()" 
                [placeholder]="'admin.name' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Rôle -->
          <div class="flex flex-col gap-2">
            <label for="search_role" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.role' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-verified"></i>
              <p-select
                id="search_role"
                [options]="roleOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.role"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey ? (selectedOption.labelKey | translate) : selectedOption.label }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey ? (option.labelKey | translate) : option.label }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Département -->
          <div class="flex flex-col gap-2">
            <label for="search_dept" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.department' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-building"></i>
              <p-select
                id="search_dept"
                [options]="departmentOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.department"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey ? (selectedOption.labelKey | translate) : selectedOption.label }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey ? (option.labelKey | translate) : option.label }}
                </ng-template>
              </p-select>
            </div>
          </div>

          <!-- Statut -->
          <div class="flex flex-col gap-2">
            <label for="search_statut" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.status' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-shield"></i>
              <p-select
                id="search_statut"
                [options]="statusOptions"
                optionLabel="labelKey"
                optionValue="value"
                [(ngModel)]="searchForm.status"
                class="onas-search-input" 
                styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
              >
                <ng-template pTemplate="selectedItem" let-selectedOption>
                  <div class="flex items-center justify-start w-full mt-1">
                    {{ selectedOption.labelKey ? (selectedOption.labelKey | translate) : selectedOption.label }}
                  </div>
                </ng-template>
                <ng-template pTemplate="item" let-option>
                  {{ option.labelKey ? (option.labelKey | translate) : option.label }}
                </ng-template>
              </p-select>
            </div>
          </div>
        </div>

        <!-- Action Buttons Row -->
        <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-6 w-full">
          <p-button 
            [label]="'admin.btn_reset' | translate" 
            icon="pi pi-refresh" 
            severity="secondary" 
            [text]="true"
            [disabled]="loading()"
            (onClick)="reset()"
            styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-all duration-300 hover:bg-onas-ui-hover w-full sm:w-auto">
          </p-button>
          <p-button 
            [label]="'admin.btn_search' | translate" 
            icon="pi pi-search" 
            severity="primary" 
            [raised]="true"
            [disabled]="loading()"
            (onClick)="search()"
            styleClass="rounded-xl font-bold text-xs px-8 py-3 transition-all duration-300 hover:shadow-md w-full sm:w-auto">
          </p-button>
        </div>
      </div>

      <!-- Data Table Card -->
        <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-6 w-full">
          <p-button 
            [label]="'admin.btn_add' | translate" 
            icon="pi pi-user-plus" 
            severity="primary" 
            (onClick)="navigateToAdd()"
            pTooltip="{{ 'admin.btn_add' | translate }}"
            tooltipPosition="bottom"
            styleClass="rounded-xl font-bold px-4 py-2 text-xs w-full sm:w-auto">
          </p-button>
        </div>
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg animate-fadein">
        <div class="overflow-x-auto w-full">
          <p-table 
            [value]="administrateurs()" 
            [loading]="false"
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginator]="true" 
            [rows]="10" 
            [rowsPerPageOptions]="[10, 20, 50, 100]"
            [totalRecords]="administrateurs().length"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-lg p-datatable-striped border-0 w-full">
            
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50">
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'admin.title' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'admin.role' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'admin.department' | translate }}</th>
                <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'admin.status' | translate }}</th>
                <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider" style="width: 100px">{{ 'police.col-actions' | translate }}</th>
              </tr>
            </ng-template>

            <ng-template pTemplate="body" let-user>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                <td class="text-sm font-bold text-onas-text-title py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'admin.title' | translate }}</span>
                  <div class="flex items-center gap-4">
                    <div class="w-10 h-10 rounded-xl bg-onas-ui-hover border border-onas-border-subtle/60 flex items-center justify-center font-bold text-xs text-onas-ui-text-accent shadow-sm flex-shrink-0">
                      {{ user.initials }}
                    </div>
                    <div class="flex flex-col min-w-0">
                      <span class="font-black text-onas-text-title text-sm leading-tight truncate">{{ user.name }}</span>
                      <span class="text-xs text-onas-text-muted font-medium truncate">{{ user.email }}</span>
                    </div>
                  </div>
                </td>
                
                <td class="text-sm font-semibold text-onas-text-body py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'admin.role' | translate }}</span>
                  <span class="px-3 py-1 bg-onas-ui-bg-pill rounded-full text-[10px] font-black text-onas-ui-text-accent uppercase tracking-wider">{{ getRolesDisplay(user.rawRoles) }}</span>
                </td>
                
                <td class="text-sm text-onas-text-muted py-5 px-8 font-medium text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'admin.department' | translate }}</span>
                  {{ user.department }}
                </td>
                
                <td class="py-5 px-8 text-center">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'admin.status' | translate }}</span>
                  <p-tag [severity]="getSeverity(user.status)" [value]="user.status === 'Actif' ? ('admin.status_active' | translate) : ('admin.status_inactive' | translate)" styleClass="rounded-full px-3 py-1 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
                </td>
                
                <td class="text-center py-5 px-8">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'police.col-actions' | translate }}</span>
                  <div class="flex justify-center">
                    <p-button 
                      icon="pi pi-eye" 
                      [text]="true" 
                      severity="secondary" 
                      [pTooltip]="'admin.view_detail' | translate"
                      tooltipPosition="top"
                      (onClick)="openDetail(user)"
                      styleClass="rounded-xl w-10 h-10 p-0">
                    </p-button>
                  </div>
                </td>
              </tr>
            </ng-template>

            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="5" class="p-0 border-0">
                  <app-empty-state 
                    [title]="'admin.no_data' | translate" 
                    [description]="'admin.no_data_desc' | translate" 
                    icon="pi pi-users">
                  </app-empty-state>
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>
      </div>
    </div>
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

    /* Override element sizing and rounding for page buttons */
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

    /* Hover effect for buttons */
    ::ng-deep .p-paginator-element:hover:not(.p-disabled):not(.p-highlight) {
      background: var(--onas-ui-hover) !important;
      border-color: var(--onas-border-card) !important;
      color: var(--onas-ui-text-accent) !important;
    }

    /* Highlight class for active page */
    ::ng-deep .p-paginator-page.p-highlight {
      background: var(--onas-primary) !important;
      color: #ffffff !important;
      border-color: var(--onas-primary) !important;
      box-shadow: 0 4px 12px rgba(59, 130, 246, 0.2) !important;
    }

    /* Dynamic left alignment for current page status using logical properties */
    ::ng-deep .p-paginator-current {
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      color: var(--onas-text-muted) !important;
      margin-inline-end: auto !important;
    }

    /* Dynamic right alignment for page size selector */
    ::ng-deep .p-paginator-rpp-select {
      margin-inline-start: auto !important;
      border-radius: 0.75rem !important;
      border-color: var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      font-size: 0.75rem !important;
      color: var(--onas-text-body) !important;
    }

    /* Mobile media query wrapping for paginator elements */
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
export class AdministrateursComponent implements OnInit {
  private readonly adminService = inject(AdministrateurService);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);

  searchForm = {
    login: '',
    name: '',
    role: 'all',
    department: 'all',
    status: 'all'
  };

  readonly statusOptions = [
    { labelKey: 'admin.status_all', value: 'all' },
    { labelKey: 'admin.status_active', value: 'Actif' },
    { labelKey: 'admin.status_inactive', value: 'Inactif' }
  ];

  readonly roleOptions = [
    { labelKey: 'admin.status_all', value: 'all' },
    { labelKey: 'admin.roles.super_admin', value: '1' },
    { labelKey: 'admin.roles.citoyens', value: '2' },
    { labelKey: 'admin.roles.demandes', value: '3' },
    { labelKey: 'admin.roles.paiements', value: '4' },
    { labelKey: 'admin.roles.notifications', value: '5' },
    { labelKey: 'admin.roles.supervision', value: '7' }
  ];

  readonly departmentOptions = [
    { labelKey: 'admin.status_all', value: 'all' },
    { labelKey: 'admin.dept_onas', value: 'Direction ONAS' },
    { labelKey: 'admin.dept_it', value: 'Direction Informatique' }
  ];

  readonly administrateurs = signal<any[]>([]);
  readonly loading = signal(false);

  ngOnInit() {
    this.search();
  }

  search() {
    this.loading.set(true);
    this.adminService.listAll().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (data) => {
        try {
          const list = Array.isArray(data) ? data : [];
          const mapped = list.map((admin, idx) => {
            const userName = admin.userName || admin.UserName || admin.login || admin.Login || 'Agent ONAS';
            const login = admin.login || admin.Login || '-';
            const roles = admin.roles || admin.Roles || [];

            let initials = 'A';
            if (userName && typeof userName === 'string') {
              initials = userName.split(' ').map((n: string) => n[0]).join('').substring(0, 2).toUpperCase();
            }

            const mockDepts = ['Direction ONAS', 'Direction Informatique'];
            const department = mockDepts[idx % mockDepts.length];
            const status = (admin.statut === '0' || admin.Statut === '0') ? 'Inactif' : 'Actif';

            return {
              id: admin.idBase || admin.IdBase || admin.login || admin.Login || `mock-${idx}`,
              initials: initials || 'A',
              name: userName,
              email: login,
              role: Array.isArray(roles) ? roles.join(', ') : (typeof roles === 'string' ? roles : 'Agent'),
              rawRoles: roles,
              department: department,
              status: status,
              createdAt: '01/01/2026 09:00',
              updatedAt: 'Aujourd\'hui'
            };
          });

          // Frontend filter
          const filtered = mapped.filter(user => {
            const matchesLogin = !this.searchForm.login ||
              user.email.toLowerCase().includes(this.searchForm.login.trim().toLowerCase());

            const matchesName = !this.searchForm.name ||
              user.name.toLowerCase().includes(this.searchForm.name.trim().toLowerCase());

            const matchesRole = this.searchForm.role === 'all' ||
              (Array.isArray(user.rawRoles) && user.rawRoles.includes(this.searchForm.role)) ||
              (typeof user.rawRoles === 'string' && user.rawRoles === this.searchForm.role);

            const matchesDept = this.searchForm.department === 'all' ||
              user.department.toLowerCase() === this.searchForm.department.toLowerCase();

            const matchesStatus = this.searchForm.status === 'all' ||
              user.status.toLowerCase() === this.searchForm.status.toLowerCase();

            return matchesLogin && matchesName && matchesRole && matchesDept && matchesStatus;
          });

          this.administrateurs.set(filtered);
        } catch (err) {
          console.error('Error mapping and filtering agents:', err);
          this.administrateurs.set([]);
        }
      },
      error: (err) => {
        console.error('Failed to load list of administrators:', err);
        this.administrateurs.set([]);
        this.messageService.add({ severity: 'error', summary: 'Erreur', detail: 'Impossible de charger la liste des agents Back Office' });
      }
    });
  }

  reset() {
    this.searchForm.login = '';
    this.searchForm.name = '';
    this.searchForm.role = 'all';
    this.searchForm.department = 'all';
    this.searchForm.status = 'all';
    this.search();
  }

  openDetail(user: any) {
    this.router.navigate(['/administrateurs', user.id]);
  }



  exportCSV() {
    const records = this.administrateurs();
    if (records.length === 0) return;

    const headers = ['Nom complet', 'Email / Login', 'Rôle', 'Département', 'Statut'];
    const rows = records.map(u => [
      `"${u.name.replace(/"/g, '""')}"`,
      `"${u.email.replace(/"/g, '""')}"`,
      `"${u.role.replace(/"/g, '""')}"`,
      `"${u.department.replace(/"/g, '""')}"`,
      `"${u.status.replace(/"/g, '""')}"`
    ]);

    const csvContent = '\uFEFF' + [headers.join(','), ...rows.map(e => e.join(','))].join('\n');
    const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.setAttribute('href', url);
    link.setAttribute('download', `agents_onas_${new Date().toISOString().slice(0, 10)}.csv`);
    link.style.visibility = 'hidden';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  getSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case 'Actif':
        return 'success';
      case 'Inactif':
        return 'danger';
      default:
        return 'info';
    }
  }

  navigateToAdd() {
    this.router.navigate(['/administrateurs/nouveau']);
  }

  getRolesDisplay(roles?: any): string {
    if (!roles) return '';
    const rolesArray = Array.isArray(roles) ? roles : [roles];
    const map: { [key: string]: string } = {
      '1': 'admin.roles.super_admin',
      '2': 'admin.roles.citoyens',
      '3': 'admin.roles.demandes',
      '4': 'admin.roles.paiements',
      '5': 'admin.roles.notifications',
      '6': 'admin.roles.supervision',
      '7': 'admin.roles.supervision'
    };
    return rolesArray.map(r => {
      const key = map[r] || r;
      return this.translate.instant(key);
    }).join(', ');
  }
}
