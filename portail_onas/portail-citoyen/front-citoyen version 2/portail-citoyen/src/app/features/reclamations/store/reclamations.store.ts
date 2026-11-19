import { inject, Injectable, signal } from '@angular/core';
import { HistoReclamationService } from '../services/histo-reclamation.service';
import { ReclamationService } from '../services/reclamation.service';
import { HistoReclamation } from '../../../core/models/histo-reclamation.model';
import { finalize, forkJoin, of, catchError } from 'rxjs';

@Injectable({
  providedIn: 'root',
})
export class ReclamationsStore {
  private reclamationService = inject(ReclamationService);
  private histoReclamationService = inject(HistoReclamationService);

  // State
  private _loading = signal<boolean>(false);
  private _error = signal<string | null>(null);
  private _reclamationsEnCoursList = signal<HistoReclamation[]>([]);
  private _reclamationsRejeteesList = signal<HistoReclamation[]>([]);

  // Selectors
  readonly loading = this._loading.asReadonly();
  readonly error = this._error.asReadonly();
  readonly reclamationsEnCoursList = this._reclamationsEnCoursList.asReadonly();
  readonly reclamationsRejeteesList = this._reclamationsRejeteesList.asReadonly();

  // Actions
  loadReclamationsEnCours() {
    this._loading.set(true);
    this._error.set(null);
    this.histoReclamationService.listEnCoursByUser()
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: HistoReclamation[]) => this._reclamationsEnCoursList.set(data),
        error: (err: any) => {
          this._error.set(err.message || 'Failed to load reclamations en cours');
          console.error('Load Reclamations En Cours Error:', err);
        }
      });
  }

  loadReclamationsRejetees() {
    this._loading.set(true);
    this._error.set(null);
    this.histoReclamationService.listAnnuleesByUser()
      .pipe(finalize(() => this._loading.set(false)))
      .subscribe({
        next: (data: HistoReclamation[]) => this._reclamationsRejeteesList.set(data),
        error: (err: any) => {
          this._error.set(err.message || 'Failed to load reclamations rejetees');
          console.error('Load Reclamations Rejetees Error:', err);
        }
      });
  }

  loadReclamations() {
    this._loading.set(true);
    this._error.set(null);
    
    forkJoin({
      enCours: this.histoReclamationService.listEnCoursByUser().pipe(
        catchError((error: any) => {
          console.error('Unable to load active reclamations', error);
          return of([] as HistoReclamation[]);
        })
      ),
      annulees: this.histoReclamationService.listAnnuleesByUser().pipe(
        catchError((error: any) => {
          console.error('Unable to load cancelled reclamations', error);
          return of([] as HistoReclamation[]);
        })
      )
    })
    .pipe(finalize(() => this._loading.set(false)))
    .subscribe({
      next: (res: { enCours: HistoReclamation[], annulees: HistoReclamation[] }) => {
        this._reclamationsEnCoursList.set(res.enCours);
        this._reclamationsRejeteesList.set(res.annulees);
      },
      error: (err: any) => {
        this._error.set(err.message || 'Failed to load reclamations');
        console.error('Load Reclamations Error:', err);
      }
    });
  }
}
