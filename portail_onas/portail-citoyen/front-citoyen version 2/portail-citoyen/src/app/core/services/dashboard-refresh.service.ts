import { inject, Injectable, computed } from '@angular/core';
import { Subject } from 'rxjs';
import { DashboardStore } from '../store/dashboard.store';
import { PolicesStore } from '../../features/polices/store/polices.store';
import { ReclamationsStore } from '../../features/reclamations/store/reclamations.store';

@Injectable({
  providedIn: 'root',
})
export class DashboardRefreshService {
  private dashboardStore = inject(DashboardStore);
  private policesStore = inject(PolicesStore);
  private reclamationsStore = inject(ReclamationsStore);

  readonly loading = computed(() => this.policesStore.loading() || this.reclamationsStore.loading());

  private refreshSubject = new Subject<void>();
  refresh$ = this.refreshSubject.asObservable();

  // Expose store selectors for widgets to subscribe to a single source
  readonly summary = this.dashboardStore.summary;
  readonly polices = this.policesStore.polices;
  readonly reclamationsEnCours = this.reclamationsStore.reclamationsEnCoursList;
  readonly reclamationsRejetees = this.reclamationsStore.reclamationsRejeteesList;

  triggerRefresh() {
    // 1. Reloading polices automatically fetches refreshAccueil and updates both PolicesStore and DashboardStore
    this.policesStore.loadPolices();

    // 2. Reload reclamations
    this.reclamationsStore.loadReclamations();

    // 3. Emit event
    this.refreshSubject.next();
  }
}
