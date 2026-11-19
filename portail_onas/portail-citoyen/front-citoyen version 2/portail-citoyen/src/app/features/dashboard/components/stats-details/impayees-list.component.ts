import { Component, inject, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TableModule } from 'primeng/table';
import { TranslateModule } from '@ngx-translate/core';
import { FacturesStore } from '../../../factures/store/factures.store';

@Component({
  selector: 'app-impayees-list',
  standalone: true,
  imports: [CommonModule, TableModule, TranslateModule],
  template: `
    <p-table [value]="store.impayeesList()" [responsiveLayout]="'stack'" [breakpoint]="'960px'" styleClass="p-datatable-sm p-datatable-striped">
      <ng-template pTemplate="header">
        <tr>
          <th class="text-[9px] uppercase tracking-widest">{{ 'stats.impayees.col-num' | translate }}</th>
          <th class="text-[9px] uppercase tracking-widest">{{ 'stats.impayees.col-type' | translate }}</th>
          <th class="text-[9px] uppercase tracking-widest">{{ 'stats.impayees.col-date' | translate }}</th>
          <th class="text-[9px] uppercase tracking-widest text-right">{{ 'stats.impayees.col-montHT' | translate }}</th>
          <th class="text-[9px] uppercase tracking-widest text-right">{{ 'stats.impayees.col-montTVA' | translate }}</th>
          <th class="text-[9px] uppercase tracking-widest text-right">{{ 'stats.impayees.col-montTTC' | translate }}</th>
          <th class="text-[9px] uppercase tracking-widest text-right">{{ 'stats.impayees.col-reste' | translate }}</th>
        </tr>
      </ng-template>
      <ng-template pTemplate="body" let-facture>
        <tr>
          <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.impayees.col-num' | translate }}</span>{{ facture.idFactBase }}</td>
          <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.impayees.col-type' | translate }}</span>{{ facture.type }}</td>
          <td><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest">{{ 'stats.impayees.col-date' | translate }}</span>{{ facture.dateOff }}</td>
          <td class="text-right lg:text-right"><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest text-left">{{ 'stats.impayees.col-montHT' | translate }}</span>{{ facture.mntHTFormated }}</td>
          <td class="text-right lg:text-right"><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest text-left">{{ 'stats.impayees.col-montTVA' | translate }}</span>{{ facture.mntTVAFormated }}</td>
          <td class="text-right lg:text-right"><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest text-left">{{ 'stats.impayees.col-montTTC' | translate }}</span>{{ facture.mntTTCFormated }}</td>
          <td class="font-bold text-red-500 text-right lg:text-right"><span class="p-column-title font-bold uppercase text-[10px] mb-2 text-slate-400 block lg:hidden tracking-widest text-left">{{ 'stats.impayees.col-reste' | translate }}</span>{{ facture.mntRSTFormated }}</td>
        </tr>
      </ng-template>
      <ng-template pTemplate="emptymessage">
        <tr>
          <td colspan="7" class="text-center p-4">{{ 'lbl_no_data' | translate }}</td>
        </tr>
      </ng-template>
    </p-table>
  `
})
export class ImpayeesListComponent implements OnInit {
  protected store = inject(FacturesStore);

  ngOnInit() {
    this.store.loadImpayees();
  }
}
