import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject, signal, OnInit } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { DividerModule } from 'primeng/divider';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { SelectButtonModule } from 'primeng/selectbutton';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MessageService } from 'primeng/api';
import { AuthService } from '@/app/core/services/auth.service';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { CommonModule } from '@angular/common';
import { LanguageService } from '@/app/core/services/language.service';

@Component({
  selector: 'app-forgot-password',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    ReactiveFormsModule,
    ButtonModule,
    DividerModule,
    InputTextModule,
    MessageModule,
    SelectButtonModule,
    IconFieldModule,
    InputIconModule,
    TranslateModule,
    AppFloatingConfigurator
  ],
  templateUrl: './forgot-password.html',
  styleUrl: './forgot-password.scss',
})
export class ForgotPassword {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  public readonly messageService = inject(MessageService);
  public readonly languageService = inject(LanguageService);
  private readonly translateService = inject(TranslateService);

  loading = signal(false);
  
  languageOptions = [
    { label: 'FR', value: 'fr' },
    { label: 'AR', value: 'ar' }
  ];

  readonly form = this.fb.nonNullable.group({
    login: ['', [Validators.required]] // Legacy uses login for forgot password email usually
  });

  onLanguageChange(event: any) {
    const lang = event.value;
    if (lang) {
      this.languageService.setLanguage(lang);
    }
  }

  isInvalid(controlName: string) {
    const control = this.form.get(controlName);
    return control?.invalid && (control.touched || this.loading());
  }

  onSubmit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    const { login } = this.form.getRawValue();

    this.authService.forgotPassword({ login }).subscribe({
      next: () => {
        this.loading.set(false);
        this.translateService.get([
          'auth.forgotPassword.toast.successTitle',
          'auth.forgotPassword.toast.successMessage'
        ]).subscribe(res => {
          this.messageService.add({
            severity: 'success',
            summary: res['auth.forgotPassword.toast.successTitle'],
            detail: res['auth.forgotPassword.toast.successMessage'],
            life: 5000
          });
        });
        this.router.navigate(['/auth/login']);
      },
      error: () => {
        this.loading.set(false);
        this.translateService.get([
          'auth.forgotPassword.toast.errorTitle',
          'auth.forgotPassword.toast.errorMessage'
        ]).subscribe(res => {
          this.messageService.add({
            severity: 'error',
            summary: res['auth.forgotPassword.toast.errorTitle'],
            detail: res['auth.forgotPassword.toast.errorMessage'],
            life: 5000
          });
        });
      }
    });
  }

  goLogin() {
    this.router.navigate(['/auth/login']);
  }
}
