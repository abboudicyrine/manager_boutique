// access-denied.ts
import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject } from '@angular/core';
import { Router, RouterModule } from '@angular/router';

import { ButtonModule } from 'primeng/button';
import { RippleModule } from 'primeng/ripple';


@Component({
  selector: 'app-access',
  standalone: true,
  imports: [RouterModule, ButtonModule, RippleModule, AppFloatingConfigurator],
  styles: [
    `
      .glass-card {
  background: rgba(255, 255, 255, 0.1);
  border: 1px solid rgba(255, 255, 255, 0.18);
  box-shadow: 0 24px 60px rgba(0, 0, 0, 0.25);
  backdrop-filter: blur(14px);
}

.brand-chip {
  width: 56px;
  height: 56px;
  border-radius: 16px;
  display: grid;
  place-items: center;
  background: rgba(255, 255, 255, 0.12);
  border: 1px solid rgba(255, 255, 255, 0.18);
}
      .text-strong {
        color: var(--text-strong);
      }
      .text-muted {
        color: var(--text-muted);
      }

      .error-code {
        font-size: 6.5rem;
        font-weight: 800;
        line-height: 1;
        letter-spacing: -3px;
        color: var(--text-strong);
      }
    `
  ],
  template: `
    <app-floating-configurator />

<div class="auth-bg min-h-screen w-full flex items-center justify-center p-3">
  <div class="w-full max-w-[860px]">
    <div class="glass-card rounded-3xl p-5 md:p-6 text-center">

      <div class="error-code mb-3">403</div>

      <div class="text-strong text-3xl font-semibold mb-2">
        Access Denied
      </div>

      <p class="text-muted mb-5">
        You don’t have permission to access this page. Please sign in with an authorized account.
      </p>

      <div class="flex flex-col md:flex-row gap-3 justify-center">
        <p-button
          label="Back to Login"
          icon="pi pi-sign-in"
          [rounded]="true"
          [raised]="true"
          (click)="goLogin()"
        ></p-button>

        <p-button
          label="Go to Dashboard"
          icon="pi pi-home"
          severity="secondary"
          [rounded]="true"
          [raised]="true"
          (click)="goHome()"
        ></p-button>
      </div>

    </div>
  </div>
</div>

  `
})
export class Access {
  private readonly router = inject(Router);

  goLogin() {
    this.router.navigate(['/auth/login']);
  }

  goHome() {
    this.router.navigate(['/dashboard']);
  }
}
