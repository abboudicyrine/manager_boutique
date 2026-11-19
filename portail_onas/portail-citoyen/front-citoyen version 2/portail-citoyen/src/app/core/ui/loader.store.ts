import { Injectable, signal, computed } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class LoaderStore {
  private readonly _activeRequests = signal(0);

  // Immediate loading state for progress bar
  readonly progressBarActive = computed(() => this._activeRequests() > 0);

  // Loading state for full-page overlay
  readonly overlayVisible = computed(() => this._activeRequests() > 0);

  start(): void {
    this._activeRequests.update((c) => c + 1);
  }

  stop(): void {
    this._activeRequests.update((c) => (c > 0 ? c - 1 : 0));
  }

  reset(): void {
    this._activeRequests.set(0);
  }
}

