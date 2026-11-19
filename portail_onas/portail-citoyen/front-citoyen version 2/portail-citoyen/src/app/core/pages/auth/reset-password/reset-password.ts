import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject, signal, OnInit } from '@angular/core';
import { AbstractControl, FormBuilder, FormsModule, ReactiveFormsModule, ValidationErrors, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PasswordModule } from 'primeng/password';
import { DividerModule } from 'primeng/divider';
import { SelectButtonModule } from 'primeng/selectbutton';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { CommonModule } from '@angular/common';
import { LanguageService } from '@/app/core/services/language.service';
import { AuthService } from '@/app/core/services/auth.service';
import { MessageService } from 'primeng/api';

function passwordsMatch(group: AbstractControl): ValidationErrors | null {
  const p = group.get('password')?.value;
  const c = group.get('confirmPassword')?.value;
  if (!p || !c) return null;
  return p === c ? null : { passwordMismatch: true };
}

@Component({
  selector: 'app-reset-password',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    ReactiveFormsModule,
    ButtonModule,
    InputTextModule,
    PasswordModule,
    MessageModule,
    DividerModule,
    SelectButtonModule,
    IconFieldModule,
    InputIconModule,
    TranslateModule,
    AppFloatingConfigurator
  ],
  templateUrl: './reset-password.html',
  styleUrl: './reset-password.scss',
})
export class ResetPassword implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  public readonly languageService = inject(LanguageService);
  private readonly authService = inject(AuthService);
  private readonly messageService = inject(MessageService);
  private readonly translate = inject(TranslateService);

  token = '';
  idchng = '';
  cle = '';
  loading = signal(false);
  
  languageOptions = [
    { label: 'FR', value: 'fr' },
    { label: 'AR', value: 'ar' }
  ];

  readonly form = this.fb.nonNullable.group(
    {
      password: ['', [Validators.required, Validators.minLength(6)]],
      confirmPassword: ['', [Validators.required]]
    },
    { validators: [passwordsMatch] }
  );

  ngOnInit() {
    this.route.queryParams.subscribe(params => {
      this.idchng = params['idchng'] ?? '';
      this.cle = params['cle'] ?? '';
      this.token = params['token'] ?? '';
      
      // For demo/dev purposes:
      if (!this.token && !this.idchng && !this.cle) {
        this.token = 'xxxx';
      }
    });
  }

  get hasValidParams(): boolean {
    return !!this.token || (!!this.idchng && !!this.cle);
  }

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
    if (!this.hasValidParams) {
      return;
    }

    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    const { password } = this.form.getRawValue();

    if (this.idchng && this.cle) {
      this.authService.resetPassword({
        idString: this.idchng,
        cle: this.cle,
        mdp: password
      }).subscribe({
        next: () => {
          this.translate.get('succes.msg-suc-mdp-changer').subscribe((msg: string) => {
            this.messageService.add({
              severity: 'success',
              detail: msg,
              life: 5000
            });
          });
          this.router.navigate(['/auth/login']).finally(() => this.loading.set(false));
        },
        error: () => {
          this.loading.set(false);
          this.translate.get('error.msg-err-chng-mdp').subscribe((msg: string) => {
            this.messageService.add({
              severity: 'error',
              detail: msg,
              life: 5000
            });
          });
        }
      });
    } else {
      // Modern/Token Reset Password Flow (demo/placeholder)
      this.router.navigate(['/auth/login']).finally(() => (this.loading.set(false)));
    }
  }

  goLogin() {
    this.router.navigate(['/auth/login']);
  }
}
