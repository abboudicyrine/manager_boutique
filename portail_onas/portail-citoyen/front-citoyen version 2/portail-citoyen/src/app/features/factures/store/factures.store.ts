import { inject, Injectable, signal } from '@angular/core';
import { FactureService } from '../services/facture.service';
import { Facture } from '../../../core/models/facture.model';
import { finalize } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class FacturesStore {
  private factureService = inject(FactureService);

  // State
  private _loading = signal<boolean>(false);
  private _impayeesList = signal<Facture[]>([]);

  // Selectors
  readonly loading = this._loading.asReadonly();
  readonly impayeesList = this._impayeesList.asReadonly();

  // Actions
  loadImpayees() {
    this._loading.set(true);
    this.factureService.listImpayeesByUser()
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: Facture[]) => this._impayeesList.set(data),
        error: (err: any) => console.error('Load Impayees Error:', err)
      });
  }
}
