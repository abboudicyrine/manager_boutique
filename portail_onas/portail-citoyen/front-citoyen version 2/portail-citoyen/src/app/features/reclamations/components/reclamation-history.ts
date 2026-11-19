import { Component, inject, OnInit, signal, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TranslateModule } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { TabsModule } from 'primeng/tabs';
import { DialogModule } from 'primeng/dialog';
import { TimelineModule } from 'primeng/timeline';
import { DividerModule } from 'primeng/divider';
import { HistoReclamationService } from '../services/histo-reclamation.service';
import { HistoReclamation } from '../../../core/models/histo-reclamation.model';
import { EmptyStateComponent } from '../../../shared/components/empty-state.component';
import { forkJoin, finalize, of, catchError } from 'rxjs';

@Component({
  selector: 'app-reclamation-history',
  standalone: true,
  imports: [
    CommonModule,
    TranslateModule,
    TableModule,
    TagModule,
    ButtonModule,
    TabsModule,
    DialogModule,
    TimelineModule,
    DividerModule,
    EmptyStateComponent
  ],
  template: `
    <div class="bg-onas-bg-card shadow-sm rounded-2xl border border-onas-border-card overflow-hidden">
      <p-tabs [value]="activeTab()" (valueChange)="onTabChange($event)">
        <p-tablist>
            <p-tab [value]="0">
                <i class="pi pi-clock mr-2"></i>
                {{ 'stats.lbl-list-reclam-encours' | translate }}
            </p-tab>
            <p-tab [value]="1">
                <i class="pi pi-times-circle mr-2"></i>
                {{ 'stats.lbl-list-reclam-rejetees' | translate }}
            </p-tab>
        </p-tablist>
        
        <p-tabpanels>
            <!-- En Cours Tab -->
            <p-tabpanel [value]="0">
                <div class="p-4">
                    @if (activeTab() === 0) {
                        @if (loading()) {
                            <div class="flex justify-center p-8">
                                <i class="pi pi-spin pi-spinner text-4xl text-onas-primary"></i>
                            </div>
                        } @else if (reclamationsEnCours().length === 0) {
                            <app-empty-state 
                                [title]="'lbl_no_data' | translate" 
                                [description]="'reclamation.empty_desc_encours' | translate" />
                        } @else {
                            <p-table [value]="reclamationsEnCours()" dataKey="numero" [paginator]="true" [rows]="5" [paginatorDropdownAppendTo]="'body'" responsiveLayout="scroll" styleClass="p-datatable-sm">
                                <ng-template pTemplate="header">
                                    <tr class="border-b border-onas-border-subtle/50">
                                        <th class="py-4 px-6">{{ 'stats.dossierscours.col-num' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossierscours.col-type' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossierscours.col-datecreation' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossierscours.col-etap' | translate }}</th>
                                        <th class="py-4 px-6"></th>
                                    </tr>
                                </ng-template>
                                <ng-template pTemplate="body" let-rec>
                                    <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                                        <td class="font-bold text-onas-ui-text-accent py-4 px-6">{{ rec.numero }}</td>
                                        <td class="text-onas-text-body py-4 px-6">{{ rec.type }}</td>
                                        <td class="text-onas-text-muted py-4 px-6">{{ rec.datecreation | date:'shortDate' }}</td>
                                        <td class="py-4 px-6">
                                            <p-tag [value]="rec.etapeencours" severity="info" [rounded]="true" />
                                        </td>
                                        <td class="py-4 px-6">
                                            <p-button icon="pi pi-eye" [rounded]="true" [text]="true" (click)="showDetails(rec)" />
                                        </td>
                                    </tr>
                                </ng-template>
                            </p-table>
                        }
                    }
                </div>
            </p-tabpanel>

            <!-- Rejetées Tab -->
            <p-tabpanel [value]="1">
                <div class="p-4">
                    @if (activeTab() === 1) {
                        @if (loading()) {
                            <div class="flex justify-center p-8">
                                <i class="pi pi-spin pi-spinner text-4xl text-onas-primary"></i>
                            </div>
                        } @else if (reclamationsAnnulees().length === 0) {
                            <app-empty-state 
                                [title]="'lbl_no_data' | translate" 
                                [description]="'reclamation.empty_desc_annulees' | translate" />
                        } @else {
                            <p-table [value]="reclamationsAnnulees()" dataKey="numero" [paginator]="true" [rows]="5" [paginatorDropdownAppendTo]="'body'" responsiveLayout="scroll" styleClass="p-datatable-sm">
                                <ng-template pTemplate="header">
                                    <tr class="border-b border-onas-border-subtle/50">
                                        <th class="py-4 px-6">{{ 'stats.dossiersrejetes.col-num' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossiersrejetes.col-type' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossiersrejetes.col-datecreation' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossiersrejetes.col-datecloture' | translate }}</th>
                                        <th class="py-4 px-6">{{ 'stats.dossiersrejetes.col-etatLib' | translate }}</th>
                                    </tr>
                                </ng-template>
                                <ng-template pTemplate="body" let-rec>
                                    <tr class="hover:bg-onas-ui-hover transition-colors border-b border-onas-border-subtle last:border-0">
                                        <td class="font-bold text-onas-text-muted py-4 px-6">{{ rec.numero }}</td>
                                        <td class="text-onas-text-body py-4 px-6">{{ rec.type }}</td>
                                        <td class="text-onas-text-muted py-4 px-6">{{ rec.datecreation | date:'shortDate' }}</td>
                                        <td class="text-onas-text-muted py-4 px-6">{{ rec.datecloture | date:'shortDate' }}</td>
                                        <td class="py-4 px-6">
                                            <p-tag [value]="rec.etatLib || ('reclamation.status_cancelled' | translate)" severity="danger" [rounded]="true" />
                                        </td>
                                    </tr>
                                </ng-template>
                            </p-table>
                        }
                    }
                </div>
            </p-tabpanel>
        </p-tabpanels>
      </p-tabs>

      <!-- Details Dialog -->
      <p-dialog 
        [(visible)]="displayDetails" 
        [modal]="true" 
        [style]="{width: '90vw', maxWidth: '1000px'}" 
        [breakpoints]="{'960px': '95vw'}"
        appendTo="body"
        styleClass="onas-dashboard-dialog">
        
        <ng-template pTemplate="header">
          <div class="flex flex-col gap-2 w-full text-start">
            <div class="flex flex-wrap items-center justify-between gap-4 w-full">
              <!-- Title -->
              <h3 class="text-xl md:text-2xl font-black text-onas-text-title tracking-tight flex items-center gap-3">
                <i class="pi pi-clock text-onas-primary text-2xl animate-pulse"></i>
                <span>{{ selectedRec()?.type }}</span>
              </h3>
              <!-- Status Badge -->
              @if (selectedRec()?.etapeencours) {
                <div class="flex items-center gap-2">
                  <span class="text-[10px] uppercase font-black tracking-widest text-onas-text-muted-alt">{{ 'reclamation.field_etapeencours' | translate }}:</span>
                  <p-tag 
                    [value]="selectedRec()?.etapeencours" 
                    [severity]="getStatusSeverity(selectedRec()?.etat)" 
                    [rounded]="true"
                    styleClass="px-3 py-1 font-black text-[10px] tracking-wider shadow-sm uppercase" />
                </div>
              }
            </div>
            
            <!-- Meta details under title -->
            <div class="flex flex-wrap items-center gap-y-2 gap-x-6 text-xs text-onas-text-muted mt-2 border-t border-onas-border-subtle/50 pt-2 w-full">
              @if (selectedRec()?.numero) {
                <span class="flex items-center gap-1.5">
                  <i class="pi pi-bookmark text-onas-primary"></i>
                  <strong>{{ 'reclamation.lbl_ref' | translate }}:</strong> {{ selectedRec()?.numero }}
                </span>
              }
              @if (selectedRec()?.contrat) {
                <span class="flex items-center gap-1.5">
                  <i class="pi pi-file text-onas-primary"></i>
                  <strong>{{ 'stats.dossierscours.col-contrat' | translate }}:</strong> {{ selectedRec()?.contrat }}
                </span>
              }
              @if (selectedRec()?.datecreation && selectedRec()?.datecreation !== '--/--/----') {
                <span class="flex items-center gap-1.5">
                  <i class="pi pi-calendar-plus text-onas-primary"></i>
                  <strong>{{ 'reclamation.lbl_date' | translate }}:</strong> {{ selectedRec()?.datecreation }}
                </span>
              }
            </div>
          </div>
        </ng-template>

        @if (selectedRec()) {
            <div class="flex flex-col gap-6">
                <!-- Progress Tracker -->
                @if (getTotalStepsCount() > 0) {
                    <div class="bg-onas-bg-soft/60 p-4 rounded-2xl border border-onas-border-card flex flex-col gap-2">
                      <div class="flex justify-between items-center text-xs font-black uppercase tracking-wider text-onas-text-muted-alt">
                        <span>{{ 'reclamation.progress_title' | translate }}</span>
                        <span class="text-onas-primary font-black">{{ getCompletedStepsCount() }} / {{ getTotalStepsCount() }}</span>
                      </div>
                      <!-- Progress Bar container -->
                      <div class="w-full bg-slate-200 dark:bg-zinc-800 h-2.5 rounded-full overflow-hidden">
                        <div class="bg-gradient-to-r from-onas-primary to-onas-accent h-full rounded-full transition-all duration-500 ease-out" 
                             [style.width.%]="getProgressPercent()"></div>
                      </div>
                    </div>
                }

                <!-- Details Grid (Backend Fields Exactly) -->
                <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-3">
                  <!-- Date de création -->
                  @if (selectedRec()?.datecreation && selectedRec()?.datecreation !== '--/--/----') {
                    <div class="bg-onas-bg-card border border-onas-border-card p-3 rounded-xl shadow-sm text-start flex flex-col gap-1">
                      <span class="text-[9px] uppercase tracking-widest text-onas-text-muted font-bold">{{ 'reclamation.field_datecreation' | translate }}</span>
                      <span class="text-xs font-black text-onas-text-title truncate">{{ selectedRec()?.datecreation }}</span>
                    </div>
                  }
                  
                  <!-- Étape en cours -->
                  @if (selectedRec()?.etapeencours) {
                    <div class="bg-onas-bg-card border border-onas-border-card p-3 rounded-xl shadow-sm text-start flex flex-col gap-1">
                      <span class="text-[9px] uppercase tracking-widest text-onas-text-muted font-bold">{{ 'reclamation.field_etapeencours' | translate }}</span>
                      <span class="text-xs font-black text-onas-text-title truncate">{{ selectedRec()?.etapeencours }}</span>
                    </div>
                  }
                  
                  <!-- Rendez-vous -->
                  @if (selectedRec()?.rendezvous && selectedRec()?.rendezvous !== '--/--/----') {
                    <div class="bg-onas-bg-card border border-onas-border-card p-3 rounded-xl shadow-sm text-start flex flex-col gap-1">
                      <span class="text-[9px] uppercase tracking-widest text-onas-text-muted font-bold">{{ 'reclamation.field_rendezvous' | translate }}</span>
                      <span class="text-xs font-black text-onas-text-title truncate">{{ selectedRec()?.rendezvous }}</span>
                    </div>
                  }
                  
                  <!-- Date de clôture -->
                  @if (selectedRec()?.datecloture && selectedRec()?.datecloture !== '--/--/----') {
                    <div class="bg-onas-bg-card border border-onas-border-card p-3 rounded-xl shadow-sm text-start flex flex-col gap-1">
                      <span class="text-[9px] uppercase tracking-widest text-onas-text-muted font-bold">{{ 'reclamation.field_datecloture' | translate }}</span>
                      <span class="text-xs font-black text-onas-text-title truncate">{{ selectedRec()?.datecloture }}</span>
                    </div>
                  }
                </div>

                <p-divider styleClass="my-0" />

                <!-- Timeline Section -->
                <div class="flex flex-col gap-2">
                    <h4 class="font-black uppercase text-xs tracking-widest text-onas-text-muted-alt mb-2">{{ 'reclamation.history_title' | translate }}</h4>
                    
                    @if (timelineEvents().length === 0) {
                        <app-empty-state 
                            [title]="'reclamation.no_history_title' | translate" 
                            [description]="'reclamation.no_history_desc' | translate" />
                    } @else {
                        <p-timeline [value]="timelineEvents()" align="left" styleClass="w-full custom-timeline">
                            <ng-template pTemplate="marker" let-event>
                                <span class="flex w-9 h-9 items-center justify-center text-white rounded-full z-10 shadow-md transition-all duration-300" 
                                      [style.backgroundColor]="event.color">
                                    <i [class]="event.icon" class="text-xs"></i>
                                </span>
                            </ng-template>
                            
                            <ng-template pTemplate="content" let-event>
                                <!-- Event Card -->
                                <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-4 shadow-sm mb-4 text-start flex flex-col gap-1.5 transition-all duration-300 hover:shadow-md">
                                  <!-- Event Label -->
                                  <span class="text-[9px] uppercase font-black tracking-widest text-onas-text-muted-alt">
                                    {{ event.label | translate }}
                                  </span>
                                  
                                  <!-- Event Value -->
                                  <div class="text-sm font-bold text-onas-text-title">
                                    @if (event.isBadge) {
                                      <p-tag [value]="event.value" [severity]="getStatusSeverity(selectedRec()?.etat)" [rounded]="true" styleClass="px-3 py-1 font-black text-[10px] tracking-wider uppercase" />
                                    } @else {
                                      <span class="text-onas-text-body font-medium">{{ event.value }}</span>
                                    }
                                  </div>
                                </div>
                            </ng-template>
                        </p-timeline>
                    }
                </div>
            </div>
        }

        <ng-template pTemplate="footer">
            <div class="flex justify-end gap-2 w-full border-t border-onas-border-subtle/50 pt-4 mt-2">
                <p-button 
                    [label]="'btn_fermer' | translate" 
                    icon="pi pi-times" 
                    [outlined]="true" 
                    severity="secondary" 
                    styleClass="rounded-xl px-5 py-2.5 font-bold text-xs uppercase tracking-wider" 
                    (click)="displayDetails = false" />
            </div>
        </ng-template>
      </p-dialog>
    </div>
  `
})
export class ReclamationHistory implements OnInit {
  private histoService = inject(HistoReclamationService);
  private cdr = inject(ChangeDetectorRef);
  
  protected reclamationsEnCours = signal<HistoReclamation[]>([]);
  protected reclamationsAnnulees = signal<HistoReclamation[]>([]);
  protected loading = signal<boolean>(false);
  protected activeTab = signal<number>(0);
  
  protected displayDetails = false;
  protected selectedRec = signal<HistoReclamation | null>(null);
  protected timelineEvents = signal<any[]>([]);

  ngOnInit() {
    this.loadData();
  }

  onTabChange(val: any) {
    if (val === null || val === undefined) {
      return;
    }
    this.activeTab.set(val);
    this.cdr.detectChanges();
  }

  showDetails(rec: HistoReclamation) {
      this.selectedRec.set(rec);
      this.displayDetails = true;
      
      const events = [];
      
      // 1. Datecreation
      if (rec.datecreation && rec.datecreation !== '--/--/----') {
          events.push({
              label: 'reclamation.field_datecreation',
              value: rec.datecreation,
              icon: 'pi pi-file-plus',
              color: '#10B981',
              isCompleted: true,
              isBadge: false
          });
      }
      
      // 2. Etapeencours
      if (rec.etapeencours) {
          events.push({
              label: 'reclamation.field_etapeencours',
              value: rec.etapeencours,
              icon: 'pi pi-cog',
              color: rec.datecloture ? '#10B981' : '#2563EB',
              isCompleted: !!rec.datecloture,
              isBadge: true
          });
      }
      
      // 3. Rendezvous
      if (rec.rendezvous && rec.rendezvous.trim() !== '' && rec.rendezvous !== '--/--/----') {
          events.push({
              label: 'reclamation.field_rendezvous',
              value: rec.rendezvous,
              icon: 'pi pi-calendar',
              color: rec.datecloture ? '#10B981' : '#3B82F6',
              isCompleted: !!rec.datecloture,
              isBadge: false
          });
      }
      
      // 4. Datecloture
      if (rec.datecloture && rec.datecloture.trim() !== '' && rec.datecloture !== '--/--/----') {
          events.push({
              label: 'reclamation.field_datecloture',
              value: rec.datecloture,
              icon: rec.etat === 'R' ? 'pi pi-times-circle' : 'pi pi-check-circle',
              color: rec.etat === 'R' ? '#EF4444' : '#10B981',
              isCompleted: true,
              isBadge: false
          });
      }
      
      // 5. Commentaire
      if (rec.commentaire && rec.commentaire.trim() !== '' && rec.commentaire !== '--/--/----') {
          events.push({
              label: 'reclamation.field_commentaire',
              value: rec.commentaire,
              icon: 'pi pi-comment',
              color: '#64748B',
              isCompleted: true,
              isBadge: false
          });
      }
      
      this.timelineEvents.set(events);
  }

  getStatusSeverity(etat?: string): 'info' | 'success' | 'danger' | 'warn' | 'secondary' {
      if (!etat) return 'info';
      switch (etat.toUpperCase()) {
          case 'C':
              return 'success';
          case 'R':
              return 'danger';
          case 'E':
          default:
              return 'info';
      }
  }

  getCompletedStepsCount(): number {
      return this.timelineEvents().filter(e => e.isCompleted).length;
  }

  getTotalStepsCount(): number {
      return this.timelineEvents().length;
  }

  getProgressPercent(): number {
      const total = this.getTotalStepsCount();
      if (total === 0) return 0;
      return (this.getCompletedStepsCount() / total) * 100;
  }

  loadData() {
    this.loading.set(true);
    forkJoin({
      enCours: this.histoService.listEnCoursByUser().pipe(
        catchError((error: any) => {
          console.error('Unable to load active reclamations', error);
          return of([] as HistoReclamation[]);
        })
      ),
      annulees: this.histoService.listAnnuleesByUser().pipe(
        catchError((error: any) => {
          console.error('Unable to load cancelled reclamations', error);
          return of([] as HistoReclamation[]);
        })
      )
    })
    .pipe(
      finalize(() => {
        this.loading.set(false);
        this.cdr.detectChanges();
      })
    )
    .subscribe({
      next: (res: { enCours: HistoReclamation[], annulees: HistoReclamation[] }) => {
        this.reclamationsEnCours.set([...res.enCours]);
        this.reclamationsAnnulees.set([...res.annulees]);
      },
      error: (err: any) => {
        console.error('Error loading history data', err);
      }
    });
  }
}
