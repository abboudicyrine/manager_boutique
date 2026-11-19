import { Component, inject, OnInit, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormGroup, FormArray, FormControl, Validators } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { CardModule } from 'primeng/card';
import { TooltipModule } from 'primeng/tooltip';
import { SelectModule } from 'primeng/select';
import { InputNumberModule } from 'primeng/inputnumber';
import { MessageService, ConfirmationService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { AuthStore } from '../../core/auth/auth.store';
import { SynchronisationStore, SyncModuleStatus } from '../../core/store/synchronisation.store';
import { SynchronisationService } from '../../core/services/synchronisation.service';

@Component({
  selector: 'app-supervision',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    TranslateModule,
    TableModule,
    TagModule,
    ButtonModule,
    CardModule,
    TooltipModule,
    SelectModule,
    InputNumberModule,
    EmptyStateComponent
  ],
  template: `
    <!-- Global Sync Overlay Loader -->
    <div *ngIf="globalSyncLoading()" class="fixed inset-0 bg-black/60 flex flex-col items-center justify-center z-[9999] backdrop-blur-sm animate-fadein">
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-8 flex flex-col items-center gap-5 shadow-2xl max-w-sm text-center">
        <div class="relative flex items-center justify-center">
          <div class="w-16 h-16 rounded-full border-4 border-onas-border-subtle border-t-onas-ui-text-accent animate-spin"></div>
          <i class="pi pi-sync text-2xl text-onas-ui-text-accent absolute animate-pulse"></i>
        </div>
        <div class="flex flex-col gap-2">
          <span class="text-sm font-black text-onas-text-title">{{ 'sync.sync_started' | translate }}</span>
          <span class="text-xs text-onas-text-muted">Veuillez patienter pendant l'exécution des modules SIC...</span>
        </div>
      </div>
    </div>

    <div class="flex flex-col gap-6 p-4 lg:p-8 animate-fadein max-w-[1600px] mx-auto min-h-screen">
      <!-- Professional Dashboard Header -->
      <div class="flex flex-col gap-4 md:flex-row md:items-center md:justify-between border-b border-onas-border-subtle/40 pb-5">
        <div class="text-start flex flex-col gap-1.5">
          <div class="flex items-center gap-2">
            <h1 class="text-xl md:text-2xl font-black text-onas-text-title tracking-tight">{{ 'system_sync.title' | translate }}</h1>
            <span class="bg-onas-ui-hover text-onas-ui-text-accent px-2 py-0.5 rounded-full text-[9px] font-bold">
              SIC LIVE
            </span>
          </div>
          <p class="text-xs text-onas-text-muted font-medium">{{ 'system_sync.subtitle' | translate }}</p>
          <div class="flex items-center gap-2 text-[10px] text-onas-text-muted/80 mt-0.5">
            <i class="pi pi-clock text-[10px]"></i>
            <span>{{ lastRefreshTime() }}</span>
          </div>
        </div>

        <div class="flex flex-col sm:flex-row sm:items-center gap-2">
          <!-- Tout synchroniser -->
          <p-button 
            [label]="'sync.btn_sync_all' | translate" 
            icon="pi pi-sync" 
            severity="primary" 
            [raised]="true"
            [loading]="store.loading() && !selectedModules.length"
            [disabled]="globalSyncLoading()"
            (click)="triggerSyncAll()"
            [ariaLabel]="'sync.btn_sync_all' | translate"
            styleClass="rounded-xl font-bold px-4 py-2 text-xs w-full sm:w-auto shadow-sm">
          </p-button>

          <!-- Synchroniser la sélection -->
          <p-button 
            [label]="('sync.btn_sync_selected' | translate) + (selectedModules.length ? ' (' + selectedModules.length + ')' : '')" 
            icon="pi pi-check-square" 
            severity="secondary" 
            [outlined]="true"
            [loading]="globalSyncLoading()"
            [disabled]="!selectedModules.length || globalSyncLoading()"
            (click)="triggerSyncSelected()"
            [ariaLabel]="'sync.btn_sync_selected' | translate"
            styleClass="rounded-xl font-bold px-4 py-2 text-xs w-full sm:w-auto hover:bg-onas-ui-hover border-onas-border-subtle/80">
          </p-button>

          <!-- Actualiser -->
          <p-button 
            icon="pi pi-refresh" 
            severity="secondary" 
            [raised]="true"
            [disabled]="globalSyncLoading()"
            (click)="refreshAll()"
            [ariaLabel]="'sync.btn_refresh' | translate"
            pTooltip="{{ 'sync.btn_refresh' | translate }}"
            tooltipPosition="bottom"
            styleClass="rounded-xl p-button-icon-only font-bold px-3 py-2 text-xs w-full sm:w-auto justify-center">
            <span class="sm:hidden font-bold text-xs ms-2">{{ 'sync.btn_refresh' | translate }}</span>
          </p-button>
        </div>
      </div>

      <!-- Responsive Status Cards Grid -->
      <div class="grid grid-cols-1 sm:grid-cols-2 lg:grid-cols-4 gap-4 lg:gap-6 animate-fadein">
        <!-- Active Modules Card -->
        <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex flex-col gap-4 transition-all hover:shadow-md">
          <div class="flex items-center justify-between">
            <span class="text-sm font-black text-onas-text-title">{{ 'sync.card_active_modules' | translate }}</span>
            <div class="w-8 h-8 rounded-lg bg-blue-500/10 flex items-center justify-center text-blue-500">
              <i class="pi pi-list text-sm"></i>
            </div>
          </div>
          <div class="mt-2 flex items-baseline gap-2">
            <span class="text-3xl font-extrabold text-onas-text-title">{{ store.activeModulesCount() }}</span>
            <span class="text-xs text-onas-text-muted">/ {{ store.modules().length }}</span>
          </div>
        </div>

        <!-- Running Syncs Card -->
        <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex flex-col gap-4 transition-all hover:shadow-md">
          <div class="flex items-center justify-between">
            <span class="text-sm font-black text-onas-text-title">{{ 'sync.card_running_syncs' | translate }}</span>
            <div class="w-8 h-8 rounded-lg flex items-center justify-center" [ngClass]="store.runningSyncsCount() > 0 ? 'bg-amber-500/10 text-amber-500' : 'bg-onas-ui-hover text-onas-text-muted'">
              <i class="pi text-sm" [ngClass]="store.runningSyncsCount() > 0 ? 'pi-spin pi-spinner' : 'pi-sync'"></i>
            </div>
          </div>
          <div class="mt-2">
            <span class="text-3xl font-extrabold text-onas-text-title">{{ store.runningSyncsCount() }}</span>
          </div>
        </div>

        <!-- Success 24h Card -->
        <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex flex-col gap-4 transition-all hover:shadow-md">
          <div class="flex items-center justify-between">
            <span class="text-sm font-black text-onas-text-title">{{ 'sync.card_success_24h' | translate }}</span>
            <div class="w-8 h-8 rounded-lg bg-green-500/10 flex items-center justify-center text-green-500">
              <i class="pi pi-check-circle text-sm"></i>
            </div>
          </div>
          <div class="mt-2">
            <span class="text-3xl font-extrabold text-green-500">{{ store.success24hCount() }}</span>
          </div>
        </div>

        <!-- Failed 24h Card -->
        <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-5 flex flex-col gap-4 transition-all hover:shadow-md">
          <div class="flex items-center justify-between">
            <span class="text-sm font-black text-onas-text-title">{{ 'sync.card_failed_24h' | translate }}</span>
            <div class="w-8 h-8 rounded-lg bg-red-500/10 flex items-center justify-center text-red-500">
              <i class="pi pi-times-circle text-sm"></i>
            </div>
          </div>
          <div class="mt-2">
            <span class="text-3xl font-extrabold text-red-500">{{ store.failed24hCount() }}</span>
          </div>
        </div>
      </div>

      <!-- Paramétrage des fréquences automatiques Card -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg animate-fadein w-full">
        <div class="p-5 border-b border-onas-border-subtle/50 text-start">
          <h2 class="text-sm font-bold text-onas-text-title">{{ 'system_sync.frequency_config.title' | translate }}</h2>
        </div>

        <div class="p-5">
          <!-- Spinner when loading configurations -->
          <div *ngIf="configLoading()" class="flex justify-center items-center py-10">
            <i class="pi pi-spin pi-spinner text-3xl text-onas-ui-text-accent"></i>
          </div>

          <form *ngIf="!configLoading()" [formGroup]="configForm" (ngSubmit)="saveConfigurations()" class="flex flex-col gap-6">
            <div formArrayName="configs" class="space-y-4">
              
              <!-- Desktop Table Headers -->
              <div class="hidden md:grid grid-cols-[minmax(240px,1fr)_150px_180px] gap-6 items-center border-b border-onas-border-subtle/30 pb-3 text-start">
                <div class="text-xs font-bold uppercase tracking-wider text-onas-text-muted">
                  {{ 'system_sync.frequency_config.module' | translate }}
                </div>
                <div class="text-xs font-bold uppercase tracking-wider text-onas-text-muted">
                  {{ 'system_sync.frequency_config.frequency' | translate }}
                </div>
                <div class="text-xs font-bold uppercase tracking-wider text-onas-text-muted">
                  {{ 'system_sync.frequency_config.scheduled_time' | translate }}
                </div>
              </div>

              <!-- List of rows (Dynamic from FormArray) -->
              <div *ngFor="let item of configsArray.controls; let i = index" [formGroupName]="i" class="border-b border-onas-border-subtle/20 last:border-0 pb-4 last:pb-0">
                
                <!-- Desktop View (md and up) -->
                <div class="hidden md:grid grid-cols-[minmax(240px,1fr)_150px_180px] gap-6 items-center text-start">
                  <!-- Module Name -->
                  <div class="flex items-center gap-3">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent shrink-0">
                      <i class="pi pi-cog text-xs"></i>
                    </div>
                    <span class="text-sm font-bold text-onas-text-title">
                      {{ 'sync.mod_' + item.get('nomObjet')?.value | translate }}
                    </span>
                  </div>

                  <!-- Frequency (InputNumber) -->
                  <div>
                    <div class="flex items-center gap-2">
                      <p-inputNumber
                        formControlName="frequence"
                        [min]="1"
                        [useGrouping]="false"
                        [maxFractionDigits]="0"
                        class="w-24"
                        inputStyleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body py-1.5 px-3 bg-onas-bg-card hover:border-onas-ui-text-accent focus:border-onas-ui-text-accent transition-colors"
                      ></p-inputNumber>
                      <span class="text-xs text-onas-text-muted font-bold">
                        {{ 'system_sync.frequency_config.hours' | translate }}
                      </span>
                    </div>
                  </div>

                  <!-- Scheduled Hour (Select) -->
                  <div>
                    <p-select
                      [options]="hourOptions"
                      optionLabel="label"
                      optionValue="value"
                      formControlName="heure"
                      styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body py-1 bg-onas-bg-card hover:border-onas-ui-text-accent focus:border-onas-ui-text-accent transition-colors"
                    ></p-select>
                  </div>
                </div>

                <!-- Mobile View (less than md) -->
                <div class="md:hidden flex flex-col gap-3 text-start bg-onas-ui-hover/30 p-4 rounded-2xl border border-onas-border-subtle/30">
                  <div class="flex items-center gap-3 border-b border-onas-border-subtle/20 pb-2">
                    <div class="w-7 h-7 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent shrink-0">
                      <i class="pi pi-cog text-xs"></i>
                    </div>
                    <span class="text-xs font-bold text-onas-text-title">
                      {{ 'sync.mod_' + item.get('nomObjet')?.value | translate }}
                    </span>
                  </div>

                  <div class="grid grid-cols-2 gap-4">
                    <!-- Frequency Input -->
                    <div class="flex flex-col gap-1.5">
                      <span class="text-[10px] font-bold text-onas-text-muted uppercase">
                        {{ 'system_sync.frequency_config.frequency' | translate }}
                      </span>
                      <div class="flex items-center gap-1.5">
                        <p-inputNumber
                          formControlName="frequence"
                          [min]="1"
                          [useGrouping]="false"
                          [maxFractionDigits]="0"
                          class="w-full"
                          inputStyleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body py-1 px-2.5 bg-onas-bg-card"
                        ></p-inputNumber>
                        <span class="text-[11px] text-onas-text-muted font-bold">
                          {{ 'system_sync.frequency_config.hours' | translate }}
                        </span>
                      </div>
                    </div>

                    <!-- Scheduled Hour Select -->
                    <div class="flex flex-col gap-1.5">
                      <span class="text-[10px] font-bold text-onas-text-muted uppercase">
                        {{ 'system_sync.frequency_config.scheduled_time' | translate }}
                      </span>
                      <p-select
                        [options]="hourOptions"
                        optionLabel="label"
                        optionValue="value"
                        formControlName="heure"
                        styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body py-0.5 bg-onas-bg-card"
                      ></p-select>
                    </div>
                  </div>
                </div>

              </div>
            </div>

            <!-- Submit Button -->
            <div class="flex justify-end pt-2">
              <p-button
                type="submit"
                [label]="'system_sync.frequency_config.save' | translate"
                icon="pi pi-save"
                severity="primary"
                [raised]="true"
                [disabled]="configForm.invalid || configForm.pristine || configSaving()"
                styleClass="rounded-xl font-bold px-5 py-2.5 text-xs w-full sm:w-auto shadow-sm"
              ></p-button>
            </div>
          </form>
        </div>
      </div>

      <!-- Modules Config - Desktop/Tablet Table -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg">
        <div class="p-5 border-b border-onas-border-subtle/50 flex items-center justify-between flex-wrap gap-2">
          <h2 class="text-sm font-bold text-onas-text-title">Modules de synchronisation SIC</h2>
        </div>

        <!-- Desktop & Tablet View -->
        <div class="hidden md:block overflow-x-auto">
          <p-table 
            [value]="store.modules()" 
            [(selection)]="selectedModules"
            dataKey="nomObjet"
            styleClass="p-datatable-lg p-datatable-striped border-0">
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50">
                <th style="width: 3rem" class="py-4 px-4 text-start">
                  <p-tableHeaderCheckbox></p-tableHeaderCheckbox>
                </th>
                <th class="py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_domain' | translate }}</th>
                <th class="hidden lg:table-cell py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_code' | translate }}</th>
                <th class="hidden lg:table-cell py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_freq' | translate }}</th>
                <th class="hidden lg:table-cell py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_sched' | translate }}</th>
                <th class="py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_last_run' | translate }}</th>
                <th class="py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_next_run' | translate }}</th>
                <th class="hidden lg:table-cell py-4 px-4 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.tbl_col_duration' | translate }}</th>
                <th class="py-4 px-4 text-xs font-bold uppercase tracking-wider text-end">{{ 'sync.tbl_col_processed' | translate }}</th>
                <th class="text-center py-4 px-4 text-xs font-bold uppercase tracking-wider">{{ 'sync.tbl_col_result' | translate }}</th>
                <th class="text-center py-4 px-4 text-xs font-bold uppercase tracking-wider">{{ 'sync.tbl_col_actions' | translate }}</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-row>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0" [ngClass]="{'opacity-60': !row.supported}">
                <td class="py-4 px-4 text-start">
                  <p-tableCheckbox [value]="row" [disabled]="!row.supported || row.currentState === 'RUNNING'"></p-tableCheckbox>
                </td>
                <td class="text-sm font-bold text-onas-text-title py-4 px-4 text-start">
                  <div class="flex items-center gap-3">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent shrink-0">
                      <i class="pi pi-cog text-xs"></i>
                    </div>
                    <span class="whitespace-nowrap">{{ 'sync.mod_' + row.nomObjet | translate }}</span>
                  </div>
                </td>
                <td class="hidden lg:table-cell text-sm text-onas-text-body py-4 px-4 text-start">
                  <span class="font-mono bg-onas-ui-hover px-2 py-0.5 rounded text-xs">{{ row.nomObjet }}</span>
                </td>
                <td class="hidden lg:table-cell text-sm text-onas-text-body py-4 px-4 text-start">
                  {{ row.configuration?.frequence ? row.configuration.frequence + 'h' : '' }}
                </td>
                <td class="hidden lg:table-cell text-sm text-onas-text-body py-4 px-4 text-start">
                  {{ row.configuration?.heure || '' }}
                </td>
                <td class="text-xs text-onas-text-muted py-4 px-4 text-start">
                  {{ row.lastExecution ? (row.lastExecution | date:'dd/MM/yyyy HH:mm') : ('sync.never_executed' | translate) }}
                </td>
                <td class="text-xs text-onas-text-muted py-4 px-4 text-start">
                  {{ row.nextExecution ? (row.nextExecution | date:'dd/MM/yyyy HH:mm') : ('sync.not_scheduled' | translate) }}
                </td>
                <td class="hidden lg:table-cell text-sm text-onas-text-body py-4 px-4 text-start">
                  {{ getDuration(row.lastHistory?.dateDebut, row.lastHistory?.dateFin) }}
                </td>
                <td class="text-sm font-black text-onas-text-title py-4 px-4 text-end">
                  {{ row.lastHistory?.nombreElements !== null && row.lastHistory?.nombreElements !== undefined ? row.lastHistory.nombreElements : '' }}
                </td>
                <td class="py-4 px-4 text-center">
                  <p-tag [severity]="getStatusSeverity(row)" [value]="getStatusLabel(row) | translate" styleClass="rounded-full px-3 py-0.5 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
                </td>
                <td class="py-4 px-4 text-center">
                  <div class="flex items-center justify-center gap-1.5">
                    <p-button 
                      icon="pi pi-play" 
                      [loading]="row.loading"
                      [disabled]="!row.supported || row.currentState === 'RUNNING' || globalSyncLoading()"
                      (click)="triggerSyncModule(row)"
                      styleClass="p-button-rounded p-button-text p-button-success p-1" 
                      pTooltip="{{ 'sync.btn_run' | translate }}">
                    </p-button>
                    <p-button 
                      icon="pi pi-history"
                      [disabled]="globalSyncLoading()"
                      (click)="filterHistory(row.nomObjet)"
                      styleClass="p-button-rounded p-button-text p-button-secondary p-1" 
                      pTooltip="{{ 'sync.btn_history' | translate }}">
                    </p-button>
                  </div>
                </td>
              </tr>
            </ng-template>
            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="11" class="p-0">
                  <app-empty-state 
                    title="Aucun module configuré" 
                    description="Aucun module de synchronisation n'est configuré dans MongoDB." 
                    icon="pi pi-cog">
                  </app-empty-state>
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>

        <!-- Mobile View (Cards) -->
        <div class="block md:hidden p-4 space-y-4">
          <div *ngFor="let row of store.modules()" class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-4 flex flex-col gap-3 relative transition-all" [ngClass]="{'opacity-60': !row.supported}">
            <!-- Title and Selection check -->
            <div class="flex items-center justify-between">
              <div class="flex items-center gap-3">
                <!-- Custom Checkbox (avoiding FormsModule/CheckboxModule dependency flow) -->
                <div *ngIf="row.supported && row.currentState !== 'RUNNING'" 
                  class="w-5 h-5 flex items-center justify-center border-2 border-onas-border-subtle rounded-md cursor-pointer transition-colors" 
                  [ngClass]="{'bg-onas-ui-text-accent border-onas-ui-text-accent': isModuleSelected(row)}" 
                  (click)="toggleSelectModule(row)">
                  <i class="pi pi-check text-white text-[9px]" *ngIf="isModuleSelected(row)"></i>
                </div>
                <div class="flex flex-col text-start">
                  <span class="text-sm font-bold text-onas-text-title">{{ 'sync.mod_' + row.nomObjet | translate }}</span>
                  <span class="text-[9px] font-mono text-onas-text-muted mt-0.5">{{ 'sync.tbl_col_code' | translate }} : {{ row.nomObjet }}</span>
                </div>
              </div>
              <p-tag [severity]="getStatusSeverity(row)" [value]="getStatusLabel(row) | translate" styleClass="rounded-full px-2.5 py-0.5 font-bold uppercase text-[9px] tracking-wider"></p-tag>
            </div>

            <!-- Parameters Grid -->
            <div class="grid grid-cols-2 gap-x-2 gap-y-2 text-[11px] border-t border-b border-onas-border-subtle/30 py-3 text-start">
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.tbl_col_freq' | translate }}</span>
                <span class="font-medium text-onas-text-body">{{ row.configuration?.frequence ? row.configuration.frequence + 'h' : '' }}</span>
              </div>
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.tbl_col_sched' | translate }}</span>
                <span class="font-medium text-onas-text-body">{{ row.configuration?.heure || '' }}</span>
              </div>
              <div class="col-span-2">
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.tbl_col_last_run' | translate }}</span>
                <span class="font-medium text-onas-text-title">{{ row.lastExecution ? (row.lastExecution | date:'dd/MM/yyyy HH:mm') : ('sync.never_executed' | translate) }}</span>
              </div>
              <div class="col-span-2">
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.tbl_col_next_run' | translate }}</span>
                <span class="font-medium text-onas-text-title">{{ row.nextExecution ? (row.nextExecution | date:'dd/MM/yyyy HH:mm') : ('sync.not_scheduled' | translate) }}</span>
              </div>
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.tbl_col_duration' | translate }}</span>
                <span class="font-medium text-onas-text-body">{{ getDuration(row.lastHistory?.dateDebut, row.lastHistory?.dateFin) }}</span>
              </div>
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.tbl_col_processed' | translate }}</span>
                <span class="font-black text-onas-text-title">{{ row.lastHistory?.nombreElements !== null && row.lastHistory?.nombreElements !== undefined ? row.lastHistory.nombreElements : '' }}</span>
              </div>
            </div>

            <!-- Actions -->
            <div class="flex items-center justify-end gap-2 pt-1">
              <p-button 
                [label]="'sync.btn_history_mobile' | translate"
                icon="pi pi-history"
                [disabled]="globalSyncLoading()"
                (click)="filterHistory(row.nomObjet)"
                styleClass="p-button-secondary p-button-outlined p-button-sm rounded-xl px-3 py-1.5 text-xs font-bold">
              </p-button>
              <p-button 
                [label]="'sync.btn_run_mobile' | translate"
                icon="pi pi-play" 
                [loading]="row.loading"
                [disabled]="!row.supported || row.currentState === 'RUNNING' || globalSyncLoading()"
                (click)="triggerSyncModule(row)"
                styleClass="p-button-success p-button-sm rounded-xl px-3.5 py-1.5 text-xs font-bold">
              </p-button>
            </div>
          </div>
        </div>
      </div>

      <!-- Sync Logs - History Card -->
      <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden transition-all hover:shadow-lg">
        <div class="p-5 border-b border-onas-border-subtle/50 flex items-center justify-between flex-wrap gap-4">
          <div class="flex items-center gap-4 flex-wrap text-start">
            <h2 class="text-sm font-bold text-onas-text-title">{{ 'sync.hist_title' | translate }}</h2>
            <!-- Active filter badge -->
            <span *ngIf="selectedHistoryModule()" class="bg-onas-ui-hover text-onas-ui-text-accent px-3 py-1 rounded-full text-xs font-bold flex items-center gap-2">
              {{ 'sync.tbl_col_domain' | translate }}: {{ 'sync.mod_' + selectedHistoryModule() | translate }}
              <i class="pi pi-times cursor-pointer hover:text-red-500 text-[10px]" (click)="clearHistoryFilter()"></i>
            </span>
          </div>
        </div>

        <!-- Desktop & Tablet View -->
        <div class="hidden md:block overflow-x-auto">
          <p-table 
            [value]="store.history()" 
            [lazy]="true"
            (onLazyLoad)="onLazyLoadHistory($event)"
            [totalRecords]="store.historyTotal()"
            [loading]="store.loading()"
            [paginator]="true"
            [rows]="10"
            [rowsPerPageOptions]="[5, 10, 20, 50]"
            [paginatorDropdownAppendTo]="'body'"
            styleClass="p-datatable-lg p-datatable-striped border-0">
            <ng-template pTemplate="header">
              <tr class="border-b border-onas-border-subtle/50">
                <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_domain' | translate }}</th>
                <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_type' | translate }}</th>
                <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_start' | translate }}</th>
                <th class="hidden lg:table-cell py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_end' | translate }}</th>
                <th class="py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_duration' | translate }}</th>
                <th class="text-end py-4 px-6 text-xs font-bold uppercase tracking-wider">{{ 'sync.hist_col_processed' | translate }}</th>
                <th class="hidden lg:table-cell py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_initiator' | translate }}</th>
                <th class="text-center py-4 px-6 text-xs font-bold uppercase tracking-wider">{{ 'sync.hist_col_result' | translate }}</th>
                <th class="hidden xl:table-cell py-4 px-6 text-xs font-bold uppercase tracking-wider text-start">{{ 'sync.hist_col_message' | translate }}</th>
              </tr>
            </ng-template>
            <ng-template pTemplate="body" let-log>
              <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                <td class="text-sm font-bold text-onas-text-title py-4 px-6 text-start">
                  <div class="flex items-center gap-3">
                    <div class="w-8 h-8 rounded-lg bg-onas-ui-hover flex items-center justify-center text-onas-ui-text-accent shrink-0">
                      <i class="pi pi-sync text-xs"></i>
                    </div>
                    <span class="whitespace-nowrap">{{ 'sync.mod_' + log.nomObjet | translate }}</span>
                  </div>
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6 text-start">
                  <span class="font-semibold text-xs py-1 px-2.5 rounded bg-onas-ui-hover text-onas-text-body">{{ log.type }}</span>
                </td>
                <td class="text-xs text-onas-text-muted py-4 px-6 text-start">
                  {{ log.dateDebut | date:'dd/MM/yyyy HH:mm:ss' }}
                </td>
                <td class="hidden lg:table-cell text-xs text-onas-text-muted py-4 px-6 text-start">
                  {{ log.dateFin && log.dateFin !== '0001-01-01T00:00:00Z' ? (log.dateFin | date:'dd/MM/yyyy HH:mm:ss') : '' }}
                </td>
                <td class="text-sm text-onas-text-body py-4 px-6 text-start">
                  {{ getDuration(log.dateDebut, log.dateFin) }}
                </td>
                <td class="text-sm font-black text-onas-text-title py-4 px-6 text-end">
                  {{ log.nombreElements !== null ? log.nombreElements : '' }}
                </td>
                <td class="hidden lg:table-cell text-sm text-onas-text-body py-4 px-6 text-start">
                  {{ log.administrateur || '' }}
                </td>
                <td class="py-4 px-6 text-center">
                  <p-tag [severity]="getSeverity(log.etat)" [value]="'sync.state_' + log.etat.toLowerCase() | translate" styleClass="rounded-full px-3 py-0.5 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
                </td>
                <td class="hidden xl:table-cell text-xs text-onas-text-body py-4 px-6 text-start">
                  <span [pTooltip]="log.erreur || log.message" tooltipPosition="left" class="cursor-help line-clamp-1 hover:text-onas-ui-text-accent font-medium max-w-[200px] block truncate">
                    {{ log.erreur || log.message || '' }}
                  </span>
                </td>
              </tr>
            </ng-template>
            <ng-template pTemplate="emptymessage">
              <tr>
                <td colspan="9" class="p-0">
                  <app-empty-state 
                    title="Aucun log disponible" 
                    description="Aucun log de synchronisation n'est disponible pour ce filtre." 
                    icon="pi pi-sync">
                  </app-empty-state>
                </td>
              </tr>
            </ng-template>
          </p-table>
        </div>

        <!-- Mobile View (History Cards) -->
        <div class="block md:hidden p-4 space-y-4">
          <div *ngFor="let log of store.history()" class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card p-4 flex flex-col gap-3 transition-all">
            <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-2.5">
              <span class="text-sm font-bold text-onas-text-title text-start">{{ 'sync.mod_' + log.nomObjet | translate }}</span>
              <p-tag [severity]="getSeverity(log.etat)" [value]="'sync.state_' + log.etat.toLowerCase() | translate" styleClass="rounded-full px-2.5 py-0.5 font-bold uppercase text-[9px] tracking-wider"></p-tag>
            </div>

            <!-- Parameters info -->
            <div class="grid grid-cols-2 gap-2 text-[11px] py-1 text-start">
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.hist_col_type' | translate }}</span>
                <span class="font-medium text-onas-text-body">{{ log.type }}</span>
              </div>
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.hist_col_duration' | translate }}</span>
                <span class="font-medium text-onas-text-body">{{ getDuration(log.dateDebut, log.dateFin) }}</span>
              </div>
              <div class="col-span-2">
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.hist_col_start' | translate }}</span>
                <span class="font-medium text-onas-text-title">{{ log.dateDebut | date:'dd/MM/yyyy HH:mm:ss' }}</span>
              </div>
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.hist_col_processed' | translate }}</span>
                <span class="font-black text-onas-text-title">{{ log.nombreElements !== null ? log.nombreElements : '' }}</span>
              </div>
              <div>
                <span class="text-onas-text-muted block mb-0.5">{{ 'sync.hist_col_initiator' | translate }}</span>
                <span class="font-medium text-onas-text-body">{{ log.administrateur || '' }}</span>
              </div>
            </div>

            <!-- Error/Message block -->
            <div *ngIf="log.erreur || log.message" class="bg-onas-ui-hover p-3 rounded-xl text-[11px] border border-onas-border-subtle/30 text-start">
              <span class="text-[9px] text-onas-text-muted block mb-1 font-bold">
                {{ log.erreur ? ('sync.hist_col_error' | translate) : ('sync.hist_col_message' | translate) }}
              </span>
              <p class="text-onas-text-body font-medium leading-relaxed break-words">{{ log.erreur || log.message }}</p>
            </div>
          </div>

          <!-- Paginator helper for Mobile -->
          <div *ngIf="store.historyTotal() > 10" class="pt-2">
            <p-table 
              [value]="[]" 
              [lazy]="true"
              (onLazyLoad)="onLazyLoadHistory($event)"
              [totalRecords]="store.historyTotal()"
              [paginator]="true"
              [rows]="10"
              [paginatorDropdownAppendTo]="'body'"
              styleClass="border-0 bg-transparent">
            </p-table>
          </div>

          <div *ngIf="!store.history().length">
            <app-empty-state 
              title="Aucun log disponible" 
              description="Aucun log de synchronisation n'est disponible pour ce filtre." 
              icon="pi pi-sync">
            </app-empty-state>
          </div>
        </div>
      </div>
    </div>
  `
})
export class SupervisionComponent implements OnInit {
  private readonly translate = inject(TranslateService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly messageService = inject(MessageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly authStore = inject(AuthStore);
  
  readonly store = inject(SynchronisationStore);
  private readonly syncService = inject(SynchronisationService);

  readonly globalSyncLoading = signal(false);
  readonly lastRefreshTime = signal<string>('');
  readonly selectedHistoryModule = signal<string>('');

  selectedModules: SyncModuleStatus[] = [];

  // Form for automatic frequencies configurations
  readonly configForm = new FormGroup({
    configs: new FormArray([])
  });

  // Track if configuration loading/saving is in progress
  readonly configLoading = signal(false);
  readonly configSaving = signal(false);

  // Hour options for the dropdown
  readonly hourOptions = Array.from({ length: 24 }, (_, i) => ({
    label: i.toString().padStart(2, '0') + ':00',
    value: i
  }));

  get configsArray(): FormArray {
    return this.configForm.get('configs') as FormArray;
  }

  ngOnInit() {
    this.refreshAll();
    this.loadConfigurations();
  }

  loadConfigurations() {
    this.configLoading.set(true);
    this.syncService.getConfigurations().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.configLoading.set(false))
    ).subscribe({
      next: (configs) => {
        const array = this.configsArray;
        array.clear();
        configs.forEach(c => {
          array.push(new FormGroup({
            nomObjet: new FormControl(c.nomObjet),
            libelle: new FormControl(c.libelle),
            frequence: new FormControl(c.frequence, [Validators.required, Validators.min(1)]),
            heure: new FormControl(c.heure, [Validators.required])
          }));
        });
        // Mark the form as pristine after loading initial values
        this.configForm.markAsPristine();
      },
      error: (err) => {
        console.error('Failed to load sync configurations', err);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: 'Impossible de charger la configuration des fréquences.'
        });
      }
    });
  }

  saveConfigurations() {
    if (this.configForm.invalid || this.configForm.pristine || this.configSaving()) {
      return;
    }

    const isAr = this.translate.currentLang === 'ar';
    const confirmTitle = this.translate.instant('system_sync.frequency_config.confirm_title');
    const confirmMsg = this.translate.instant('system_sync.frequency_config.confirm_msg');
    const acceptLabel = this.translate.instant('system_sync.frequency_config.confirm');
    const rejectLabel = this.translate.instant('system_sync.frequency_config.cancel');

    this.confirmationService.confirm({
      header: confirmTitle,
      message: confirmMsg,
      acceptLabel: acceptLabel,
      rejectLabel: rejectLabel,
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.configSaving.set(true);
        this.globalSyncLoading.set(true);

        const payload = {
          configurations: this.configsArray.value
        };

        this.syncService.updateConfigurations(payload.configurations).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.configSaving.set(false);
            this.globalSyncLoading.set(false);
          })
        ).subscribe({
          next: () => {
            this.messageService.add({
              severity: 'success',
              summary: this.translate.instant('system_sync.frequency_config.confirm_title'),
              detail: this.translate.instant('system_sync.frequency_config.success')
            });
            // Reload configuration and refresh modules status to recalculate next execution dates
            this.loadConfigurations();
            this.refreshAll();
          },
          error: (err) => {
            const errorMsg = err.error?.message || err.message || 'Erreur lors de la mise à jour.';
            this.messageService.add({
              severity: 'error',
              summary: 'Erreur',
              detail: errorMsg
            });
          }
        });
      }
    });
  }

  refreshAll() {
    this.store.loadStatus();
    this.loadHistoryData();
    this.lastRefreshTime.set(
      (this.translate.currentLang === 'ar' ? 'آخر تحديث: ' : 'Dernière actualisation : ') + 
      new Date().toLocaleDateString(this.translate.currentLang === 'ar' ? 'ar-TN' : 'fr-FR') + ' ' + 
      new Date().toLocaleTimeString(this.translate.currentLang === 'ar' ? 'ar-TN' : 'fr-FR', { hour: '2-digit', minute: '2-digit', second: '2-digit' })
    );
  }

  loadHistoryData() {
    this.store.loadHistory(1, 10, this.selectedHistoryModule());
  }

  onLazyLoadHistory(event: any) {
    const page = Math.floor((event.first || 0) / (event.rows || 10)) + 1;
    const pageSize = event.rows || 10;
    this.store.loadHistory(page, pageSize, this.selectedHistoryModule());
  }

  filterHistory(nomObjet: string) {
    this.selectedHistoryModule.set(nomObjet);
    this.loadHistoryData();
  }

  clearHistoryFilter() {
    this.selectedHistoryModule.set('');
    this.loadHistoryData();
  }

  toggleSelectModule(row: SyncModuleStatus) {
    const index = this.selectedModules.findIndex(m => m.nomObjet === row.nomObjet);
    if (index >= 0) {
      this.selectedModules.splice(index, 1);
    } else {
      this.selectedModules.push(row);
    }
  }

  isModuleSelected(row: SyncModuleStatus): boolean {
    return this.selectedModules.some(m => m.nomObjet === row.nomObjet);
  }

  triggerSyncModule(row: SyncModuleStatus) {
    const isAr = this.translate.currentLang === 'ar';
    const modLabel = this.translate.instant('sync.mod_' + row.nomObjet);

    this.confirmationService.confirm({
      header: this.translate.instant('sync.confirm_title'),
      message: isAr 
        ? `هل تريد إطلاق مزامنة ${modLabel} ؟`
        : `Lancer la synchronisation ${modLabel} ?`,
      acceptLabel: isAr ? 'تأكيد' : 'Confirmer',
      rejectLabel: isAr ? 'إلغاء' : 'Annuler',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.store.setModuleLoading(row.nomObjet, true);

        this.syncService.runModule(row.nomObjet).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.store.setModuleLoading(row.nomObjet, false);
          })
        ).subscribe({
          next: (res) => {
            let processedCountInfo = '';
            if (row.nomObjet === 'UTL' && res.details) {
              const u = res.details.utilisateurs || 0;
              const r = res.details.roles || 0;
              processedCountInfo = isAr 
                ? ` (المستخدمون: ${u}، الصلاحيات: ${r})`
                : ` (Utilisateurs: ${u}, Rôles: ${r})`;
            } else if (res.processedCount !== undefined && res.processedCount !== null) {
              processedCountInfo = isAr 
                ? ` (${res.processedCount} البيانات المعالجة)` 
                : ` (${res.processedCount} données traitées)`;
            }

            this.messageService.add({ 
              severity: 'success', 
              summary: this.translate.instant('sync.state_success'), 
              detail: this.translate.instant('sync.sync_success') + processedCountInfo 
            });
            this.refreshAll();
          },
          error: (err) => {
            const errorMsg = err.error?.message || err.message || this.translate.instant('sync.sync_failed');
            this.messageService.add({ 
              severity: 'error', 
              summary: this.translate.instant('sync.state_failed'), 
              detail: errorMsg 
            });
            this.refreshAll();
          }
        });
      }
    });
  }

  triggerSyncSelected() {
    if (!this.selectedModules.length) {
      this.messageService.add({ 
        severity: 'warn', 
        summary: 'Attention', 
        detail: this.translate.instant('sync.no_module_selected') 
      });
      return;
    }

    const isAr = this.translate.currentLang === 'ar';
    const modulesToRun = this.selectedModules.map(m => m.nomObjet);

    this.confirmationService.confirm({
      header: this.translate.instant('sync.confirm_title'),
      message: isAr
        ? `أنت على وشك إطلاق عملية المزامنة لـ ${modulesToRun.length} مجالات. قد تستغرق هذه العملية عدة دقائق. هل تريد الاستمرار؟`
        : `Vous allez lancer la synchronisation de ${modulesToRun.length} domaines. Cette opération peut prendre plusieurs minutes. Voulez-vous continuer ?`,
      acceptLabel: isAr ? 'تأكيد' : 'Confirmer',
      rejectLabel: isAr ? 'إلغاء' : 'Annuler',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.globalSyncLoading.set(true);

        this.syncService.runModules(modulesToRun).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.globalSyncLoading.set(false))
        ).subscribe({
          next: () => {
            this.messageService.add({ 
              severity: 'success', 
              summary: this.translate.instant('sync.state_success'), 
              detail: this.translate.instant('sync.sync_success') 
            });
            this.selectedModules = [];
            this.refreshAll();
          },
          error: (err) => {
            const errorMsg = err.error?.message || err.message || this.translate.instant('sync.sync_failed');
            this.messageService.add({ 
              severity: 'error', 
              summary: this.translate.instant('sync.state_failed'), 
              detail: errorMsg 
            });
            this.refreshAll();
          }
        });
      }
    });
  }

  triggerSyncAll() {
    const isAr = this.translate.currentLang === 'ar';

    this.confirmationService.confirm({
      header: this.translate.instant('sync.confirm_title'),
      message: isAr
        ? 'أنت على وشك إطلاق عملية المزامنة لجميع المجالات. قد تستغرق هذه العملية عدة دقائق. هل تريد الاستمرار؟'
        : 'Vous allez lancer la synchronisation de tous les domaines. Cette opération peut prendre plusieurs minutes. Voulez-vous continuer ?',
      acceptLabel: isAr ? 'تأكيد' : 'Confirmer',
      rejectLabel: isAr ? 'إلغاء' : 'Annuler',
      icon: 'pi pi-exclamation-triangle',
      accept: () => {
        this.globalSyncLoading.set(true);

        this.syncService.runAll().pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.globalSyncLoading.set(false))
        ).subscribe({
          next: () => {
            this.messageService.add({ 
              severity: 'success', 
              summary: this.translate.instant('sync.state_success'), 
              detail: this.translate.instant('sync.sync_success') 
            });
            this.selectedModules = [];
            this.refreshAll();
          },
          error: (err) => {
            const errorMsg = err.error?.message || err.message || this.translate.instant('sync.sync_failed');
            this.messageService.add({ 
              severity: 'error', 
              summary: this.translate.instant('sync.state_failed'), 
              detail: errorMsg 
            });
            this.refreshAll();
          }
        });
      }
    });
  }

  getDuration(start: string, end: string): string {
    if (!start || !end || end === '0001-01-01T00:00:00Z' || end === '0001-01-01T00:00:00') return '';
    const s = new Date(start).getTime();
    const e = new Date(end).getTime();
    const diff = e - s;
    if (diff <= 0 || isNaN(diff)) return '';
    
    const sec = Math.floor(diff / 1000);
    const min = Math.floor(sec / 60);
    if (min > 0) {
      return `${min}m ${sec % 60}s`;
    }
    return `${sec}s`;
  }

  getStatusLabel(row: SyncModuleStatus): string {
    if (row.currentState === 'RUNNING') {
      return 'sync.state_running';
    }
    if (row.lastResult) {
      return 'sync.state_' + row.lastResult.toLowerCase();
    }
    return row.supported ? 'sync.never_executed' : 'sync.state_idle';
  }

  getStatusSeverity(row: SyncModuleStatus): 'success' | 'warn' | 'danger' | 'info' | undefined {
    if (row.currentState === 'RUNNING') return 'warn';
    if (!row.lastResult) return 'info';
    switch (row.lastResult.toUpperCase()) {
      case 'SUCCESS':
        return 'success';
      case 'FAILED':
        return 'danger';
      default:
        return 'info';
    }
  }

  getSeverity(status: string | null): 'success' | 'warn' | 'danger' | 'info' | undefined {
    if (!status) return 'info';
    switch (status.toUpperCase()) {
      case 'SUCCESS':
        return 'success';
      case 'RUNNING':
        return 'warn';
      case 'FAILED':
        return 'danger';
      default:
        return 'info';
    }
  }
}
