import { inject, Injectable, signal, computed } from '@angular/core';
import { Utilisateur } from '../models/utilisateur.model';
import { Reclamation } from '../models/reclamation.model';

import { DashboardService } from '../../features/dashboard/services/dashboard.service';



import { finalize } from 'rxjs';

export interface DashboardSummary {
  nbreImpayees: number;
  nbreNotification: number;
  nbreReclamEnCours: number;
  nbreReclamEnAnnul: number;
}

@Injectable({
  providedIn: 'root',
})
export class DashboardStore {
  private dashboardService = inject(DashboardService);

  // State
  private _loading = signal<boolean>(false);
  private _error = signal<string | null>(null);
  private _summary = signal<DashboardSummary | null>(null);
  private _reclamations = signal<Reclamation[]>([]);

  
  // Detail Lists



  // Selectors
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();
  readonly summary = this._summary.asReadonly();
  readonly reclamations = this._reclamations.asReadonly();





  // Computed

  readonly hasSummary = computed(() => this._summary() !== null);

  // Actions
  loadDashboardData() {
    this._loading.set(true);
    this._error.set(null);

    this.dashboardService.refreshAccueil()
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: Utilisateur) => {
          this._summary.set({
            nbreImpayees: data.nbreImpayees ?? 0,
            nbreNotification: data.nbreNotification ?? 0,
            nbreReclamEnCours: data.nbreReclamEnCours ?? 0,
            nbreReclamEnAnnul: data.nbreReclamEnAnnul ?? 0,
          });

        },
        error: (err) => {
          this._error.set(err.message || 'Failed to load dashboard data');
          console.error('DashboardStore Error:', err);
        }
      });
  }







  setSummary(summary: DashboardSummary) {
    this._summary.set(summary);
  }

  setReclamations(reclamations: Reclamation[]) {
    this._reclamations.set(reclamations);
  }

  setError(message: string | null) {
    this._error.set(message);
  }
}
