import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject, signal } from '@angular/core';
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
  selector: 'app-resend-validation',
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
  templateUrl: './resend-validation.html',
  styleUrl: './resend-validation.scss',
})
export class ResendValidation {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  public readonly messageService = inject(MessageService);
  public readonly languageService = inject(LanguageService);
  private readonly translate = inject(TranslateService);

  loading = signal(false);
  
  languageOptions = [
    { label: 'FR', value: 'fr' },
    { label: 'AR', value: 'ar' }
  ];

  readonly form = this.fb.nonNullable.group({
    login: ['', [Validators.required, Validators.email]]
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

    this.authService.resendValidationEmail({ login }).subscribe({
      next: (data: any) => {
        this.loading.set(false);
        if (data && data.exceptMessage) {
          this.messageService.add({
            severity: 'error',
            detail: data.exceptMessage,
            life: 6000
          });
        } else {
          this.translate.get('alrt_mail_conf').subscribe((msg: string) => {
            this.messageService.add({
              severity: 'success',
              detail: msg,
              life: 6000
            });
          });
          this.router.navigate(['/auth/login']);
        }
      },
      error: () => {
        this.loading.set(false);
        this.translate.get('error.msg-err-sys').subscribe((msg: string) => {
          this.messageService.add({
            severity: 'error',
            detail: msg,
            life: 6000
          });
        });
      }
    });
  }

  goLogin() {
    this.router.navigate(['/auth/login']);
  }
}
