import { Injectable, inject, signal, computed } from '@angular/core';
import { SynchronisationService } from '../services/synchronisation.service';
import { finalize } from 'rxjs/operators';

export interface SyncModuleStatus {
  nomObjet: string;
  libelle: string;
  supported: boolean;
  configuration: any;
  lastHistory: any;
  currentState: 'IDLE' | 'RUNNING';
  nextExecution: string | null;
  lastExecution: string | null;
  lastResult: 'SUCCESS' | 'FAILED' | 'RUNNING' | null;
  loading?: boolean;
}

export interface SynchronisationConfig {
  nomObjet: string;
  libelle: string;
  frequence: number;
  heure: number;
}

@Injectable({ providedIn: 'root' })
export class SynchronisationStore {
  private readonly syncService = inject(SynchronisationService);

  private readonly _modules = signal<SyncModuleStatus[]>([]);
  private readonly _history = signal<any[]>([]);
  private readonly _historyTotal = signal<number>(0);
  private readonly _loading = signal<boolean>(false);
  private readonly _currentPage = signal<number>(1);
  private readonly _pageSize = signal<number>(10);
  private readonly _selectedFilter = signal<string>('');

  readonly modules = this._modules.asReadonly();
  readonly history = this._history.asReadonly();
  readonly historyTotal = this._historyTotal.asReadonly();
  readonly loading = this._loading.asReadonly();
  readonly currentPage = this._currentPage.asReadonly();
  readonly pageSize = this._pageSize.asReadonly();
  readonly selectedFilter = this._selectedFilter.asReadonly();

  // Synthetic stats cards
  readonly activeModulesCount = computed(() => this._modules().filter(m => m.supported).length);
  readonly runningSyncsCount = computed(() => this._modules().filter(m => m.currentState === 'RUNNING').length);
  
  // Calculate success/failure counts in last 24h
  readonly success24hCount = computed(() => {
    const limit = new Date(Date.now() - 24 * 60 * 60 * 1000);
    return this._history().filter(h => h.etat === 'SUCCESS' && new Date(h.dateDebut) >= limit).length;
  });

  readonly failed24hCount = computed(() => {
    const limit = new Date(Date.now() - 24 * 60 * 60 * 1000);
    return this._history().filter(h => h.etat === 'FAILED' && new Date(h.dateDebut) >= limit).length;
  });

  loadStatus() {
    this._loading.set(true);
    return this.syncService.getStatus().pipe(
      finalize(() => this._loading.set(false))
    ).subscribe({
      next: (data) => {
        this._modules.set(data || []);
      },
      error: (err) => {
        console.error('Failed to load sync status', err);
      }
    });
  }

  loadHistory(page: number, pageSize: number, nomObjet?: string) {
    this._currentPage.set(page);
    this._pageSize.set(pageSize);
    this._selectedFilter.set(nomObjet || '');
    this._loading.set(true);

    return this.syncService.getHistory(page, pageSize, nomObjet).pipe(
      finalize(() => this._loading.set(false))
    ).subscribe({
      next: (res) => {
        this._history.set(res.items || []);
        this._historyTotal.set(res.total || 0);
      },
      error: (err) => {
        console.error('Failed to load sync history', err);
      }
    });
  }

  setModuleLoading(nomObjet: string, isLoading: boolean) {
    this._modules.update(mods => mods.map(m => m.nomObjet === nomObjet ? { ...m, loading: isLoading } : m));
  }
}
