import { Component, inject, Input, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableModule } from 'primeng/table';
import { TranslateModule } from '@ngx-translate/core';
import { ReclamationsStore } from '../../../reclamations/store/reclamations.store';

@Component({
  selector: 'app-reclamations-list',
  standalone: true,
  imports: [CommonModule, TableModule, TranslateModule],
  template: `
    @if (type === 'encours') {
      <p-table [value]="store.reclamationsEnCoursList()" [responsiveLayout]="'stack'" [breakpoint]="'960px'" styleClass="p-datatable-sm p-datatable-striped">
        <ng-template pTemplate="header">
          <tr>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossierscours.col-num' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossierscours.col-contrat' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossierscours.col-type' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossierscours.col-datecreation' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossierscours.col-etap' | translate }}</th>
          </tr>
        </ng-template>
        <ng-template pTemplate="body" let-rec>
          <tr>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossierscours.col-num' | translate }}</span>{{ rec.numero }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossierscours.col-contrat' | translate }}</span>{{ rec.contrat }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossierscours.col-type' | translate }}</span>{{ rec.type }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossierscours.col-datecreation' | translate }}</span>{{ rec.datecreation }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossierscours.col-etap' | translate }}</span>{{ rec.etapeencours }}</td>
          </tr>
        </ng-template>
        <ng-template pTemplate="emptymessage">
          <tr>
            <td colspan="5" class="text-center p-4">{{ 'lbl_no_data' | translate }}</td>
          </tr>
        </ng-template>
      </p-table>
    } @else {
      <p-table [value]="store.reclamationsRejeteesList()" [responsiveLayout]="'stack'" [breakpoint]="'960px'" styleClass="p-datatable-sm p-datatable-striped">
        <ng-template pTemplate="header">
          <tr>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossiersrejetes.col-num' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossiersrejetes.col-contrat' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossiersrejetes.col-type' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossiersrejetes.col-datecreation' | translate }}</th>
            <th class="text-[9px] uppercase tracking-widest">{{ 'stats.dossiersrejetes.col-datecloture' | translate }}</th>
          </tr>
        </ng-template>
        <ng-template pTemplate="body" let-rec>
          <tr>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossiersrejetes.col-num' | translate }}</span>{{ rec.numero }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossiersrejetes.col-contrat' | translate }}</span>{{ rec.contrat }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossiersrejetes.col-type' | translate }}</span>{{ rec.type }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossiersrejetes.col-datecreation' | translate }}</span>{{ rec.datecreation }}</td>
            <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.dossiersrejetes.col-datecloture' | translate }}</span>{{ rec.datecloture }}</td>
          </tr>
        </ng-template>
        <ng-template pTemplate="emptymessage">
          <tr>
            <td colspan="5" class="text-center p-4">{{ 'lbl_no_data' | translate }}</td>
          </tr>
        </ng-template>
      </p-table>
    }
  `
})
export class ReclamationsListComponent implements OnInit {
  @Input() type: 'encours' | 'rejetes' = 'encours';
  protected store = inject(ReclamationsStore);

  ngOnInit() {
    this.store.loadReclamations();
  }
}
