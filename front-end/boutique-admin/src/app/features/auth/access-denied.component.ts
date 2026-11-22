import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterModule } from '@angular/router';
import { TranslateModule } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-access-denied',
  standalone: true,
  imports: [CommonModule, RouterModule, TranslateModule, ButtonModule],
  template: `
    <div class="min-h-screen flex items-center justify-center bg-slate-50 dark:bg-zinc-950 p-6">
      <div class="max-w-md w-full bg-white dark:bg-zinc-900 border border-slate-200 dark:border-zinc-800 rounded-3xl p-8 shadow-xl text-center">
        <div class="w-16 h-16 mx-auto mb-4 rounded-2xl bg-red-100 dark:bg-red-950/50 flex items-center justify-center text-red-600 dark:text-red-400">
          <i class="pi pi-lock text-3xl"></i>
        </div>
        <h2 class="text-2xl font-bold text-slate-800 dark:text-white mb-2">
          {{ 'auth.access_denied_title' | translate }}
        </h2>
        <p class="text-slate-500 dark:text-zinc-400 mb-6 text-sm">
          {{ 'auth.access_denied_desc' | translate }}
        </p>
        <div class="flex flex-col gap-3">
          <p-button
            [label]="'auth.btn_back_login' | translate"
            icon="pi pi-sign-in"
            styleClass="w-full bg-emerald-600 hover:bg-emerald-700 border-none"
            (onClick)="onBackToLogin()"
          />
        </div>
      </div>
    </div>
  `
})
export class AccessDeniedComponent {
  private readonly authService = inject(AuthService);

  onBackToLogin(): void {
    this.authService.logout();
  }
}
