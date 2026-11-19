import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject, signal, OnInit } from '@angular/core';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DividerModule } from 'primeng/divider';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PasswordModule } from 'primeng/password';
import { RippleModule } from 'primeng/ripple';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MessageService } from 'primeng/api';
import { AuthService } from '@/app/core/services/auth.service';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { Location, CommonModule } from '@angular/common';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    ButtonModule,
    CheckboxModule,
    DividerModule,
    InputTextModule,
    PasswordModule,
    RippleModule,
    ReactiveFormsModule,
    MessageModule,
    IconFieldModule,
    InputIconModule,
    TranslateModule,
    AppFloatingConfigurator
  ],
  templateUrl: './login.html',
  styleUrl: './login.scss',
})
export class Login implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  public readonly messageService = inject(MessageService);
  private readonly translate = inject(TranslateService);
  private readonly route = inject(ActivatedRoute);
  private readonly location = inject(Location);

  loading = signal(false);
  private activationProcessed = false;

  // Reactive form - Using 'login' and 'mdp' to match legacy Backend Utilisateur model
  readonly form = this.fb.nonNullable.group({
    login: ['', [Validators.required]],
    mdp: ['', [Validators.required]],
    rememberMe: [false]
  });

  ngOnInit(): void {
    this.handleAccountValidation();
    this.handleLegacyResetPasswordRedirect();
  }

  private handleLegacyResetPasswordRedirect() {
    this.route.queryParams.subscribe((params) => {
      const returnUrl = params['returnUrl'];
      if (returnUrl && (returnUrl.includes('security/changepw') || returnUrl.includes('changepw'))) {
        const queryParams: any = {};
        const urlParts = returnUrl.split('?');
        if (urlParts.length > 1) {
          const searchParams = new URLSearchParams(urlParts[1]);
          searchParams.forEach((value, key) => {
            queryParams[key] = value;
          });
        }
        
        // Merge with window.location.hash parameters if any
        const hash = window.location.hash;
        if (hash) {
          const hashParts = hash.split('?');
          if (hashParts.length > 1) {
            const searchParams = new URLSearchParams(hashParts[1]);
            searchParams.forEach((value, key) => {
              queryParams[key] = value;
            });
          }
        }

        this.router.navigate(['/auth/reset-password'], { queryParams });
      } else {
        // Also check window.location.hash directly
        const hash = window.location.hash;
        if (hash && (hash.includes('security/changepw') || hash.includes('changepw'))) {
          const queryParams: any = {};
          const hashParts = hash.split('?');
          if (hashParts.length > 1) {
            const searchParams = new URLSearchParams(hashParts[1]);
            searchParams.forEach((value, key) => {
              queryParams[key] = value;
            });
          }
          this.router.navigate(['/auth/reset-password'], { queryParams });
        }
      }
    });
  }

  private handleAccountValidation() {
    this.route.queryParams.subscribe((params) => {
      const id = params['id'];
      if (id && id !== '' && !this.activationProcessed) {
        this.activationProcessed = true;
        this.loading.set(true);
        this.authService.Validation(id).subscribe({
          next: () => {
            this.loading.set(false);
            this.translate.get([
              'auth.activation.successTitle',
              'auth.activation.successMessage'
            ]).subscribe((res) => {
              this.messageService.add({
                severity: 'success',
                summary: res['auth.activation.successTitle'],
                detail: res['auth.activation.successMessage'],
                life: 6000
              });
            });
            this.router.navigate([], {
              queryParams: { id: null },
              queryParamsHandling: 'merge',
              replaceUrl: true
            });
          },
          error: (err) => {
            this.loading.set(false);
            this.translate.get([
              'auth.activation.errorTitle',
              'auth.activation.errorMessage'
            ]).subscribe((res) => {
              this.messageService.add({
                severity: 'error',
                summary: res['auth.activation.errorTitle'],
                detail: res['auth.activation.errorMessage'],
                life: 6000
              });
            });
            this.router.navigate([], {
              queryParams: { id: null },
              queryParamsHandling: 'merge',
              replaceUrl: true
            });
          }
        });
      }
    });
  }

  get loginCtrl() {
    return this.form.controls.login;
  }

  get mdpCtrl() {
    return this.form.controls.mdp;
  }

  isInvalid(controlName: string) {
    const control = this.form.get(controlName);
    return control?.invalid && (control.touched || this.loading());
  }

  goSignup() {
    this.router.navigate(['/auth/signup']);
  }

  onForgotPassword() {
    this.router.navigate(['/auth/forgot-password']);
  }

  onResendValidation() {
    this.router.navigate(['/auth/resend-validation']);
  }

  onSubmit() {
    const { login, mdp, rememberMe } = this.form.getRawValue();

    if (!login || !mdp) {
      this.translate.get('error.msg-err-log-obl').subscribe((msg: string) => {
        this.messageService.add({
          severity: 'error',
          detail: msg,
          life: 5000
        });
      });
      return;
    }

    this.loading.set(true);

    this.authService.login({ login, mdp }, rememberMe).subscribe({
      next: (data: any) => {
        this.loading.set(false);
        if (!data.bloquer && !data.unauthorized && !data.enAttente) {
          // AuthStore.setSession already handles storage in a legacy-compatible way
          this.router.navigate(['/dashboard']);
        } else if (data.bloquer === '1') {
          this.translate.get('error.msg-err-compte-reellement-bloque').subscribe((msg: string) => {
            this.messageService.add({ severity: 'error', detail: msg, life: 8000 });
          });
        } else if (data.enAttente === '1') {
          this.translate.get('error.msg-err-compte-bloque').subscribe((msg: string) => {
            this.messageService.add({ severity: 'error', detail: msg, life: 8000 });
          });
        } else if (data.unauthorized === '1') {
          this.translate.get('error.msg-err-log-inc').subscribe((msg: string) => {
            this.messageService.add({ severity: 'error', detail: msg, life: 8000 });
          });
        }
      },
      error: () => {
        this.loading.set(false);
      }
    });
  }
}
