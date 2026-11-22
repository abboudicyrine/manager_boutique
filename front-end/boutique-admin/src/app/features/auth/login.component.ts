import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { AuthService } from '../../core/services/auth.service';
import { LanguageService } from '../../core/services/language.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    TranslateModule,
    ButtonModule,
    InputTextModule,
    PasswordModule,
    MessageModule
  ],
  template: `
    <div class="min-h-screen flex flex-col justify-center items-center bg-slate-50 dark:bg-zinc-950 px-4 py-8 relative">
      <!-- Language Switcher in Header -->
      <div class="absolute top-6 right-6 flex items-center gap-2 z-20">
        <button
          type="button"
          (click)="switchLanguage('fr')"
          [class.font-bold]="languageService.currentLang() === 'fr'"
          [class.text-emerald-600]="languageService.currentLang() === 'fr'"
          class="px-3 py-1.5 rounded-lg border border-slate-200 dark:border-zinc-800 text-sm bg-white dark:bg-zinc-900 text-slate-700 dark:text-zinc-300 hover:bg-slate-100 dark:hover:bg-zinc-800 transition-colors"
        >
          FR
        </button>
        <button
          type="button"
          (click)="switchLanguage('ar')"
          [class.font-bold]="languageService.currentLang() === 'ar'"
          [class.text-emerald-600]="languageService.currentLang() === 'ar'"
          class="px-3 py-1.5 rounded-lg border border-slate-200 dark:border-zinc-800 text-sm bg-white dark:bg-zinc-900 text-slate-700 dark:text-zinc-300 hover:bg-slate-100 dark:hover:bg-zinc-800 transition-colors"
        >
          العربية
        </button>
      </div>

      <!-- Login Card -->
      <div class="w-full max-w-md bg-white dark:bg-zinc-900 border border-slate-200 dark:border-zinc-800 shadow-xl rounded-3xl p-8 sm:p-10 transition-all">
        <!-- Logo / Brand Header -->
        <div class="text-center mb-8">
          <div class="w-16 h-16 mx-auto mb-4 rounded-2xl bg-emerald-600 text-white flex items-center justify-center shadow-lg shadow-emerald-500/30">
            <i class="pi pi-shop text-3xl"></i>
          </div>
          <h1 class="text-2xl sm:text-3xl font-extrabold text-slate-900 dark:text-white tracking-tight">
            {{ 'brand.name' | translate }}
          </h1>
          <p class="text-sm font-medium text-emerald-600 dark:text-emerald-400 mt-1 uppercase tracking-wider">
            {{ 'brand.portal' | translate }}
          </p>
          <p class="text-xs text-slate-400 dark:text-zinc-500 mt-1">
            {{ 'brand.subtitle' | translate }}
          </p>
        </div>

        <!-- Global Error Banner -->
        @if (errorMessage()) {
          <div class="mb-6 p-4 rounded-xl bg-red-50 dark:bg-red-950/40 border border-red-200 dark:border-red-900/60 text-red-700 dark:text-red-300 text-sm flex items-center gap-3">
            <i class="pi pi-exclamation-circle text-lg flex-shrink-0"></i>
            <span>{{ errorMessage() }}</span>
          </div>
        }

        <!-- Form -->
        <form [formGroup]="loginForm" (ngSubmit)="onSubmit()" class="flex flex-col gap-5">
          <!-- Email Field -->
          <div class="flex flex-col gap-1.5">
            <label for="email" class="text-sm font-semibold text-slate-700 dark:text-zinc-300">
              {{ 'auth.email_label' | translate }}
            </label>
            <div class="relative">
              <input
                pInputText
                id="email"
                type="email"
                formControlName="email"
                [placeholder]="'auth.email_placeholder' | translate"
                class="w-full text-base py-3 px-4 rounded-xl"
                [class.p-invalid]="isFieldInvalid('email')"
              />
            </div>
            @if (isFieldInvalid('email')) {
              @if (loginForm.get('email')?.hasError('required')) {
                <span class="text-xs text-red-600 dark:text-red-400">
                  {{ 'auth.email_required' | translate }}
                </span>
              }
              @if (loginForm.get('email')?.hasError('email')) {
                <span class="text-xs text-red-600 dark:text-red-400">
                  {{ 'auth.email_invalid' | translate }}
                </span>
              }
            }
          </div>

          <!-- Password Field -->
          <div class="flex flex-col gap-1.5">
            <label for="password" class="text-sm font-semibold text-slate-700 dark:text-zinc-300">
              {{ 'auth.password_label' | translate }}
            </label>
            <div class="w-full">
              <p-password
                id="password"
                formControlName="password"
                [placeholder]="'auth.password_placeholder' | translate"
                [toggleMask]="true"
                [feedback]="false"
                styleClass="w-full"
                inputStyleClass="w-full text-base py-3 px-4 rounded-xl"
              ></p-password>
            </div>
            @if (isFieldInvalid('password')) {
              <span class="text-xs text-red-600 dark:text-red-400">
                {{ 'auth.password_required' | translate }}
              </span>
            }
          </div>

          <!-- Submit Button -->
          <p-button
            type="submit"
            [label]="(loading() ? 'auth.logging_in' : 'auth.btn_login') | translate"
            [icon]="loading() ? 'pi pi-spin pi-spinner' : 'pi pi-sign-in'"
            [loading]="loading()"
            [disabled]="loginForm.invalid || loading()"
            styleClass="w-full py-3.5 mt-2 bg-emerald-600 hover:bg-emerald-700 border-none rounded-xl text-base font-bold shadow-md shadow-emerald-500/20"
          ></p-button>
        </form>
      </div>

      <!-- Footer Info -->
      <footer class="mt-8 text-center text-xs text-slate-400 dark:text-zinc-500">
        © 2026 Boutique Manager — V1 SaaS
      </footer>
    </div>
  `
})
export class LoginComponent {
  private readonly fb = inject(FormBuilder);
  private readonly authService = inject(AuthService);
  private readonly router = inject(Router);
  private readonly translate = inject(TranslateService);
  readonly languageService = inject(LanguageService);

  readonly loading = signal(false);
  readonly errorMessage = signal<string | null>(null);

  readonly loginForm: FormGroup = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]]
  });

  isFieldInvalid(field: string): boolean {
    const control = this.loginForm.get(field);
    return !!(control && control.invalid && (control.dirty || control.touched));
  }

  switchLanguage(lang: string): void {
    this.languageService.setLanguage(lang);
  }

  onSubmit(): void {
    if (this.loginForm.invalid) {
      this.loginForm.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.errorMessage.set(null);

    const { email, password } = this.loginForm.value;

    this.authService.login({ email, password }).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.role === 'ADMIN_BOUTIQUE') {
          this.router.navigate(['/dashboard']);
        } else {
          this.errorMessage.set(this.translate.instant('auth.role_not_allowed') || 'Accès réservé exclusivement aux comptes commerçants.');
          this.authService.logout();
        }
      },
      error: (err) => {
        this.loading.set(false);
        if (err.status === 401) {
          this.errorMessage.set(this.translate.instant('auth.invalid_credentials') || 'Email ou mot de passe incorrect.');
        } else if (err.status === 403) {
          this.errorMessage.set(err.error?.message || this.translate.instant('auth.account_suspended') || 'Compte ou boutique suspendu(e).');
        } else if (err.status === 0) {
          this.errorMessage.set(this.translate.instant('auth.network_error') || 'Impossible de joindre le serveur API (vérifiez que le backend est démarré).');
        } else {
          this.errorMessage.set(err.error?.message || this.translate.instant('auth.generic_error') || 'Une erreur est survenue lors de la connexion.');
        }
      }
    });
  }
}
