import { Component, OnInit, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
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
import { UserService } from '../../core/services/user.service';
import { AuthStore } from '../../core/auth/auth.store';

@Component({
  selector: 'app-citoyens',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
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
        [title]="'citoyens.title' | translate" 
        [subtitle]="('citoyens.subtitle' | translate) + (citoyens().length > 0 ? ' (' + citoyens().length + ' ' + ('citoyens.found_suffix' | translate) + ')' : '')">
        <div actions class="flex items-center gap-3 w-full sm:w-auto">
          <p-button 
            [label]="'citoyens.btn_export' | translate" 
            icon="pi pi-download" 
            [text]="true"
            severity="secondary" 
            (onClick)="exportCSV()"
            [disabled]="citoyens().length === 0"
            styleClass="rounded-xl font-bold px-4 py-2 text-xs w-full sm:w-auto">
          </p-button>
        </div>
      </app-page-header>

      <!-- Premium Government-style Search Panel V2 -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 shadow-sm transition-all duration-300 hover:shadow-md animate-fadein">
        <div class="flex items-center gap-3 mb-6">
          <div class="w-9 h-9 rounded-xl bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent">
            <i class="pi pi-search text-sm"></i>
          </div>
          <div class="flex flex-col">
            <h2 class="text-xs font-bold text-onas-text-title leading-tight">{{ 'citoyens.search_title' | translate }}</h2>
            <p class="text-[10px] text-onas-text-muted font-medium">{{ 'citoyens.search_desc' | translate }}</p>
          </div>
        </div>

        <div class="grid grid-cols-1 md:grid-cols-2 lg:grid-cols-3 gap-6">
          <!-- E-mail -->
          <div class="flex flex-col gap-2">
            <label for="search_login" class="text-[11px] font-bold text-onas-text-title">{{ 'citoyens.email' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-user"></i>
              <input 
                id="search_login"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.login" 
                (keydown.enter)="search()" 
                [placeholder]="'citoyens.email' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Nom Complet -->
          <div class="flex flex-col gap-2">
            <label for="search_name" class="text-[11px] font-bold text-onas-text-title">{{ 'citoyens.name' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-id-card"></i>
              <input 
                id="search_name"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.name" 
                (keydown.enter)="search()" 
                [placeholder]="'citoyens.name' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Téléphone -->
          <div class="flex flex-col gap-2">
            <label for="search_telPro" class="text-[11px] font-bold text-onas-text-title">{{ 'citoyens.tel_pro' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-phone"></i>
              <input 
                id="search_telPro"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.telPro" 
                (keydown.enter)="search()" 
                [placeholder]="'citoyens.tel_pro' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Référence -->
          <div class="flex flex-col gap-2">
            <label for="search_reference" class="text-[11px] font-bold text-onas-text-title">{{ 'citoyens.reference' | translate }}</label>
            <div class="onas-search-input-wrapper">
              <i class="pi pi-hashtag"></i>
              <input 
                id="search_reference"
                pInputText 
                type="text" 
                [(ngModel)]="searchForm.reference" 
                (keydown.enter)="search()" 
                [placeholder]="'citoyens.reference' | translate" 
                class="onas-search-input" 
              />
            </div>
          </div>

          <!-- Statut -->
          <div class="flex flex-col gap-2">
            <label for="search_statut" class="text-[11px] font-bold text-onas-text-title">{{ 'citoyens.status' | translate }}</label>
             <div class="onas-search-input-wrapper">
              <i class="pi pi-verified"></i>
            <p-select
              id="search_statut"
              [options]="statusOptions"
              optionLabel="labelKey"
              optionValue="value"
              [(ngModel)]="searchForm.statut"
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
          </div>

        <!-- Action Buttons Row -->
        <div class="flex flex-col sm:flex-row items-stretch sm:items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-6 w-full">
          <p-button 
            [label]="'citoyens.btn_reset' | translate" 
            icon="pi pi-refresh" 
            severity="secondary" 
            [text]="true"
            [disabled]="loading()"
            (onClick)="reset()"
            styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-all duration-300 hover:bg-onas-ui-hover w-full sm:w-auto">
          </p-button>
          <p-button 
            [label]="'citoyens.btn_search' | translate" 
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
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg animate-fadein">
        <div class="overflow-x-auto w-full">
          <p-table 
            [value]="citoyens()" 
            [loading]="false"
            [responsiveLayout]="'stack'" 
            [breakpoint]="'960px'"
            [paginator]="true"
            [rows]="10"
            [rowsPerPageOptions]="[10, 20, 50, 100]"
            [totalRecords]="citoyens().length"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-lg p-datatable-striped border-0 w-full">
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50">
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'citoyens.title' | translate }}</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'citoyens.reference' | translate }} / ID</th>
                <th class="py-5 px-8 text-xs font-bold uppercase tracking-wider text-start">{{ 'citoyens.tel_pro' | translate }}</th>
                <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider">{{ 'citoyens.status' | translate }}</th>
                <th class="text-center py-5 px-8 text-xs font-bold uppercase tracking-wider" style="width: 160px">{{ 'police.col-actions' | translate }}</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-citoyen>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                <td class="text-sm font-bold text-onas-text-title py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'citoyens.title' | translate }}</span>
                  <div class="flex items-center gap-4">
                    <div class="w-10 h-10 rounded-xl bg-onas-ui-hover border border-onas-border-subtle/60 flex items-center justify-center font-bold text-xs text-onas-ui-text-accent shadow-sm flex-shrink-0">
                      {{ citoyen.initials }}
                    </div>
                    <div class="flex flex-col min-w-0">
                      <span class="font-black text-onas-text-title text-sm leading-tight truncate">{{ citoyen.name }}</span>
                      <span class="text-xs text-onas-text-muted font-medium truncate">{{ citoyen.email }}</span>
                    </div>
                  </div>
                </td>
                <td class="text-xs font-semibold text-onas-text-body py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'citoyens.reference' | translate }} / ID</span>
                  {{ citoyen.reference }}
                </td>
                <td class="text-xs text-onas-text-body py-5 px-8 text-start">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-start">{{ 'citoyens.tel_pro' | translate }}</span>
                  {{ citoyen.phone }}
                </td>
                <td class="py-5 px-8 text-center">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'citoyens.status' | translate }}</span>
                  <p-tag [severity]="getSeverity(citoyen.status)" [value]="citoyen.status" styleClass="rounded-full px-3 py-1 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
                </td>
                <td class="text-center py-5 px-8">
                  <span class="p-column-title font-bold uppercase text-[9px] mb-2 text-onas-text-muted block lg:hidden tracking-widest text-center">{{ 'police.col-actions' | translate }}</span>
                  <div class="flex justify-center gap-2">
                    <p-button 
                      icon="pi pi-eye" 
                      [text]="true" 
                      severity="secondary" 
                      [pTooltip]="'citoyens.view_detail' | translate"
                      [routerLink]="['/citoyens', citoyen.id]"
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
                    [title]="'citoyens.no_data' | translate" 
                    [description]="'citoyens.no_data_desc' | translate" 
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
export class CitoyensComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly authStore = inject(AuthStore);
  private readonly messageService = inject(MessageService);
  private readonly destroyRef = inject(DestroyRef);

  searchForm = {
    login: '',
    name: '',
    telPro: '',
    reference: '',
    statut: '2' // defaults to 'Tous' (bypass filter)
  };

  readonly statusOptions = [
    { labelKey: 'citoyens.status_all', value: '2' },
    { labelKey: 'citoyens.status_active', value: '1' },
    { labelKey: 'citoyens.status_waiting', value: '0' }
  ];

  readonly citoyens = signal<any[]>([]);
  readonly loading = signal(false);
  readonly hasSearched = signal(false);

  ngOnInit() {
    // Automatically load the first 100 citizens on init
    this.search(true);
  }

  search(isInitial = false) {
    this.loading.set(true);

    // Build search payload dynamically
    const criteria: any = {
      Limit: 100
    };

    if (!isInitial) {
      const loginVal = this.searchForm.login ? this.searchForm.login.trim() : '';
      const nameVal = this.searchForm.name ? this.searchForm.name.trim() : '';
      const telProVal = this.searchForm.telPro ? this.searchForm.telPro.trim() : '';
      const referenceVal = this.searchForm.reference ? this.searchForm.reference.trim() : '';
      const statutVal = this.searchForm.statut;

      if (loginVal) {
        criteria.Login = loginVal;
        criteria.LoginForFilter = loginVal;
      }
      if (nameVal) {
        criteria.Name = nameVal;
      }
      if (telProVal) {
        criteria.TelPro = telProVal;
      }
      if (referenceVal) {
        criteria.Reference = referenceVal;
      }
      if (statutVal && statutVal !== '2') {
        criteria.Statut = statutVal;
      }
    } else {
      criteria.Statut = '2';
    }

    this.userService.getUsersBySearch(criteria).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (data) => {
        this.hasSearched.set(true);
        try {
          const list = Array.isArray(data) ? data : [];

          // De-duplicate list by _id/id string value if available, else idBase+reference, else do not deduplicate
          const seen = new Set<string>();
          const uniqueList: any[] = [];
          for (const user of list) {
            const rawId = user.id || user._id || user.Id;
            let idStr = '';
            if (rawId) {
              if (typeof rawId === 'string') {
                idStr = rawId;
              } else if (typeof rawId === 'object') {
                if (rawId.$oid) {
                  idStr = rawId.$oid;
                } else {
                  try {
                    idStr = JSON.stringify(rawId);
                  } catch (e) {
                    idStr = '';
                  }
                }
              }
            }

            let key = '';
            if (idStr) {
              key = `id:${idStr}`;
            } else {
              const idBase = user.idBase || user.IdBase || '';
              const reference = user.reference || user.Reference || '';
              if (idBase || reference) {
                key = `base_ref:${idBase}_${reference}`;
              } else {
                key = `random:${Math.random()}`;
              }
            }

            if (!seen.has(key)) {
              seen.add(key);
              uniqueList.push(user);
            }
          }

          const mapped = uniqueList.map(user => {
            const name = user.name || user.Name || 'Sans Nom';
            let initials = 'C';
            if (name && typeof name === 'string') {
              initials = name.split(' ').map((n: string) => n[0]).join('').substring(0, 2).toUpperCase();
            }
            const email = user.login || user.Login || '-';
            const cin = user.numPieceIdentite || user.NumPieceIdentite || '-';
            const phone = user.telPro || user.TelPro || user.telMob || user.TelMob || user.telPers || user.TelPers || '-';
            const refVal = user.reference || user.Reference || user.idBase || user.IdBase || '-';

            // Prioritize IdBase or Login, fallback to Mongo ObjectId
            let idVal = user.idBase || user.IdBase || user.login || user.Login;
            if (!idVal) {
              const rawId = user.id || user._id || user.Id;
              if (rawId) {
                if (typeof rawId === 'string') {
                  idVal = rawId;
                } else if (typeof rawId === 'object' && rawId.$oid) {
                  idVal = rawId.$oid;
                }
              }
            }

            // Format status directly using localized names depending on configuration
            const isActif = user.statut === '1' || user.Statut === '1';
            const isWaiting = user.statut === '0' || user.Statut === '0';
            const isBlocked = user.statut === '3' || user.Statut === '3';
            const status = isActif ? 'Actif' : (isBlocked ? 'Bloqué' : (isWaiting ? 'En attente' : 'À vérifier'));

            return {
              id: idVal,
              initials: initials || 'C',
              name: name,
              email: email,
              cin: cin,
              reference: refVal,
              phone: phone,
              contractsCount: user.listRole ? user.listRole.length : 0,
              status: status,
              raw: user
            };
          });
          this.citoyens.set(mapped);
        } catch (err) {
          console.error('Error mapping citizens:', err);
          this.citoyens.set([]);
        }
      },
      error: (err) => {
        this.hasSearched.set(true);
        console.error('Failed to load citizens:', err);
        this.citoyens.set([]);
        this.messageService.add({ severity: 'error', summary: 'Erreur', detail: 'Impossible de charger les citoyens' });
      }
    });
  }

  reset() {
    this.searchForm.login = '';
    this.searchForm.name = '';
    this.searchForm.telPro = '';
    this.searchForm.reference = '';
    this.searchForm.statut = '2';
    this.search(true);
  }

  validate(citoyen: any) {
    const adminLogin = this.authStore.user()?.login || 'admin';
    const initTraced = {
      administrateur: { Login: adminLogin },
      utilisateur: { Login: citoyen.email }
    };
    this.loading.set(true);
    this.userService.validateUser(initTraced).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: () => {
        this.messageService.add({ severity: 'success', summary: 'Succès', detail: `Compte ${citoyen.name} validé avec succès` });
        this.search();
      },
      error: (err) => {
        console.error('Validation failed:', err);
        this.messageService.add({ severity: 'error', summary: 'Erreur', detail: 'Échec de la validation' });
      }
    });
  }

  resetPassword(citoyen: any) {
    const adminLogin = this.authStore.user()?.login || 'admin';
    const initTraced = {
      administrateur: { Login: adminLogin },
      utilisateur: { Login: citoyen.email }
    };
    this.loading.set(true);
    this.userService.resetPassword(initTraced).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (res: any) => {
        this.messageService.add({
          severity: 'success',
          summary: 'Mot de passe réinitialisé',
          detail: `Nouveau mot de passe : ${res.password}`,
          life: 15000
        });
      },
      error: (err) => {
        console.error('Reset password failed:', err);
        this.messageService.add({ severity: 'error', summary: 'Erreur', detail: 'Échec de la réinitialisation' });
      }
    });
  }

  exportCSV() {
    const records = this.citoyens();
    if (records.length === 0) return;

    const headers = ['Nom complet', 'Email / Login', 'Référence', 'Téléphone', 'Statut'];
    const rows = records.map(c => [
      `"${c.name.replace(/"/g, '""')}"`,
      `"${c.email.replace(/"/g, '""')}"`,
      `"${c.reference.replace(/"/g, '""')}"`,
      `"${c.phone.replace(/"/g, '""')}"`,
      `"${c.status.replace(/"/g, '""')}"`
    ]);

    const csvContent = '\uFEFF' + [headers.join(','), ...rows.map(e => e.join(','))].join('\n');
    const blob = new Blob([csvContent], { type: 'text/csv;charset=utf-8;' });
    const url = URL.createObjectURL(blob);
    const link = document.createElement('a');
    link.setAttribute('href', url);
    link.setAttribute('download', `citoyens_onas_${new Date().toISOString().slice(0, 10)}.csv`);
    link.style.visibility = 'hidden';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
  }

  getSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case 'Actif':
        return 'success';
      case 'En attente':
      case 'En attente / Inactif':
        return 'warn';
      case 'Bloqué':
      case 'À vérifier':
        return 'danger';
      default:
        return 'info';
    }
  }
}
