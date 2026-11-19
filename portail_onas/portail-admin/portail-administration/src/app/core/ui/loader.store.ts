import { Injectable, signal, computed } from '@angular/core';

@Injectable({ providedIn: 'root' })
export class LoaderStore {
  private readonly _count = signal(0);
  private readonly _overlayVisible = signal(false);

  private timer: any = null;
  private watchdogTimer: any = null;

  // Immediate loading state for progress bar
  readonly progressBarActive = computed(() => this._count() > 0);
  
  // Delayed loading state for full-page overlay
  readonly overlayVisible = this._overlayVisible.asReadonly();

  start(delayMs = 400): void {
    this._count.update((c) => c + 1);

    // Start safety watchdog if this is the first request
    if (this._count() === 1) {
      this.startWatchdog(30000); // 30 seconds safety limit
    }

    // Only schedule overlay show on first request to avoid flickering for fast APIs
    if (this._count() === 1 && !this._overlayVisible()) {
      clearTimeout(this.timer);
      this.timer = setTimeout(() => {
        if (this._count() > 0) this._overlayVisible.set(true);
      }, delayMs);
    }
  }

  stop(): void {
    this._count.update((c) => (c > 0 ? c - 1 : 0));

    if (this._count() === 0) {
      this.clearWatchdog();
      clearTimeout(this.timer);
      this.timer = null;
      this._overlayVisible.set(false);
    }
  }

  reset(): void {
    this.clearWatchdog();
    clearTimeout(this.timer);
    this.timer = null;
    this._count.set(0);
    this._overlayVisible.set(false);
  }

  private startWatchdog(timeoutMs: number): void {
    this.clearWatchdog();
    this.watchdogTimer = setTimeout(() => {
      console.warn(`[LoaderStore] Safety timeout reached (${timeoutMs}ms). Resetting loader.`);
      this.reset();
    }, timeoutMs);
  }

  private clearWatchdog(): void {
    if (this.watchdogTimer) {
      clearTimeout(this.watchdogTimer);
      this.watchdogTimer = null;
    }
  }
}
