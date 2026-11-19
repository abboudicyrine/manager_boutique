import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject, signal, OnInit, DestroyRef } from '@angular/core';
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
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';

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
  private readonly destroyRef = inject(DestroyRef);

  loading = signal(false);

  // Reactive form - Using 'login' and 'mdp' to match legacy Backend Utilisateur model
  readonly form = this.fb.nonNullable.group({
    login: ['', [Validators.required]],
    mdp: ['', [Validators.required]],
    rememberMe: [false]
  });

  ngOnInit(): void {
    this.handleAccountValidation();
  }

  private handleAccountValidation() {
    this.route.queryParams.pipe(
      takeUntilDestroyed(this.destroyRef)
    ).subscribe((params) => {
      const id = params['id'];
      if (id && id !== '') {
        this.authService.Validation(id).pipe(
          takeUntilDestroyed(this.destroyRef)
        ).subscribe({
          next: () => {
            this.translate.get('msg_compte_active_succes').subscribe((msg) => {
              this.messageService.add({
                severity: 'success',
                detail: msg,
                life: 5000
              });
            });
            this.location.replaceState(this.location.path().split('?')[0], '');
          },
          error: () => {
            this.translate.get('msg_compte_active_erreur').subscribe((msg) => {
              this.messageService.add({
                severity: 'error',
                detail: msg,
                life: 5000
              });
            });
            this.location.replaceState(this.location.path().split('?')[0], '');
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

  onForgotPassword() {
    this.router.navigate(['/auth/forgot-password']);
  }

  onSubmit() {
    const { login, mdp } = this.form.getRawValue();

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

    this.authService.login({ login, mdp }).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (data: any) => {
        if (!data.bloquer && !data.unauthorized) {
          // AuthStore.setSession already handles storage in a legacy-compatible way
          this.router.navigate(['/dashboard']);
        } else if (data.bloquer === '1') {
          this.translate.get('error.msg-err-compte-bloque').subscribe((msg: string) => {
            this.messageService.add({ severity: 'error', detail: msg, life: 8000 });
          });
        } else if (data.unauthorized === '1') {
          this.translate.get('error.msg-err-log-inc').subscribe((msg: string) => {
            this.messageService.add({ severity: 'error', detail: msg, life: 8000 });
          });
        }
      },
      error: () => {}
    });
  }
}
