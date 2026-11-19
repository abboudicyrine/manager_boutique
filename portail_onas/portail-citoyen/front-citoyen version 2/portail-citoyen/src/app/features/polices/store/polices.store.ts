import { inject, Injectable, signal, computed } from '@angular/core';
import { PoliceService } from '../services/police.service';
import { HistoRoleClient } from '../../../core/models/histo-role-client.model';
import { Utilisateur } from '../../../core/models/utilisateur.model';
import { DashboardStore } from '../../../core/store/dashboard.store';
import { finalize } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class PolicesStore {
  private policeService = inject(PoliceService);
  private dashboardStore = inject(DashboardStore);

  // State
  private _loading = signal<boolean>(false);
  private _error = signal<string | null>(null);
  private _polices = signal<HistoRoleClient[]>([]);
  private _selectedPolice = signal<HistoRoleClient | null>(null);

  // Selectors
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();
  readonly polices = this._polices.asReadonly();
  readonly selectedPolice = this._selectedPolice.asReadonly();

  // Computed
  readonly hasPolices = computed(() => this._polices().length > 0);

  // Actions
  loadPolices() {
    this._loading.set(true);
    this._error.set(null);
    this.policeService.refreshAccueil()
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: Utilisateur) => {
          this._polices.set(data.listRole ?? []);
          this.dashboardStore.setSummary({
            nbreImpayees: data.nbreImpayees ?? 0,
            nbreNotification: data.nbreNotification ?? 0,
            nbreReclamEnCours: data.nbreReclamEnCours ?? 0,
            nbreReclamEnAnnul: data.nbreReclamEnAnnul ?? 0,
          });
        },
        error: (err: any) => {
          this._error.set(err.message || 'Failed to load user contracts');
          console.error('Load Polices Error:', err);
        }
      });
  }

  addContract(contract: HistoRoleClient, callback?: (data: any) => void) {
    this._loading.set(true);
    this._error.set(null);
    this.policeService.addContrat(contract)
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: any) => {
          if (data.except == null) {
            this.loadPolices();
          } else {
            this._error.set(data.except);
          }
          if (callback) callback(data);
        },
        error: (err: any) => {
          this._error.set(err.message || 'Failed to add contract');
          if (callback) callback({ except: err.message || 'Failed to add contract' });
        }
      });
  }

  removeContract(contract: HistoRoleClient, callback?: (data: any) => void) {
    this._loading.set(true);
    this._error.set(null);
    this.policeService.enleverContrat(contract)
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: any) => {
          this.loadPolices();
          if (callback) callback(data);
        },
        error: (err: any) => {
          this._error.set(err.message || 'Failed to remove contract');
          if (callback) callback({ except: err.message || 'Failed to remove contract' });
        }
      });
  }

  selectPolice(police: HistoRoleClient | null) {
    this._selectedPolice.set(police);
  }

  setPolices(polices: HistoRoleClient[]) {
    this._polices.set(polices);
  }
}
