import { AppFloatingConfigurator } from '@/app/core/layout/component/app.floatingconfigurator';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormBuilder, FormsModule, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { ButtonModule } from 'primeng/button';
import { CheckboxModule } from 'primeng/checkbox';
import { DividerModule } from 'primeng/divider';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { PasswordModule } from 'primeng/password';
import { RippleModule } from 'primeng/ripple';
import { SelectModule } from 'primeng/select';
import { IconFieldModule } from 'primeng/iconfield';
import { InputIconModule } from 'primeng/inputicon';
import { MessageService } from 'primeng/api';
import { AuthService } from '@/app/core/services/auth.service';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { CommonModule } from '@angular/common';

function passwordsMatch(group: AbstractControl) {
  const p = group.get('mdp')?.value;
  const c = group.get('confirmMdp')?.value;

  if (!p || !c) return null;
  return p === c ? null : { passwordMismatch: true };
}

@Component({
  selector: 'app-signup',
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
    SelectModule,
    IconFieldModule,
    InputIconModule,
    TranslateModule,
    AppFloatingConfigurator
  ],
  templateUrl: './signup.html',
  styleUrl: './signup.scss',
})
export class Signup {
  private readonly fb = inject(FormBuilder);
  private readonly router = inject(Router);
  private readonly authService = inject(AuthService);
  public readonly messageService = inject(MessageService);
  private readonly translate = inject(TranslateService);

  loading = signal(false);

  readonly listTypePiece = [
    {
      id: 'CIN',
      libelle: "Carte d'identité nationale",
      libelle_ar: 'بطاقة التعريف الوطنية',
    },
    {
      id: 'MATFISC',
      libelle: 'Matricule fiscal',
      libelle_ar: 'الرقم الضريبي',
    },
    {
      id: 'ONAS',
      libelle: 'Référence ONAS',
      libelle_ar: 'المرجع',
    }
  ];

  // Legacy Regex
  private readonly emailRegex = /^[a-z0-9._%+-]+@[a-z0-9.-]+\.[a-z]{2,4}$/;
  private readonly mdpRegex = /(?=.*\d)(?=.*[a-z])(?=.*[A-Z]).{8,}.[\(-\+\@\&\é\#\è\ç\$]/;

  readonly form = this.fb.nonNullable.group(
    {
      name: ['', [Validators.required]],
      login: ['', [Validators.required, Validators.pattern(this.emailRegex)]],
      mdp: ['', [Validators.required, Validators.pattern(this.mdpRegex)]],
      confirmMdp: ['', [Validators.required]],
      typePieceIdentite: [null as any, [Validators.required]],
      numPieceIdentite: ['', [Validators.required]],
      adress: ['', [Validators.required]],
      codeOnas: ['', [Validators.required]],
      acceptTerms: [false, [Validators.requiredTrue]]
    },
    { validators: [passwordsMatch] }
  );

  isInvalid(controlName: string) {
    const control = this.form.get(controlName);
    return control?.invalid && (control.touched || this.loading());
  }

  showPasswordMismatch(): boolean {
    const groupMismatch = this.form.errors?.['passwordMismatch'];
    const confirmTouched = this.form.controls.confirmMdp.touched || this.loading();
    return !!groupMismatch && confirmTouched;
  }

  onSubmit() {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    const formValue = this.form.getRawValue();
    
    const utilisateur = {
        name: formValue.name,
        login: formValue.login,
        mdp: formValue.mdp,
        adress: formValue.adress,
        typePieceIdentite: formValue.typePieceIdentite.id,
        numPieceIdentite: formValue.numPieceIdentite,
        codeOnas: formValue.codeOnas
    };

    this.authService.register(utilisateur).subscribe({
      next: (data: any) => {
        this.loading.set(false);
        if (data != null) {
          if (data.exist) {
            this.translate.get('error.msg-cmpt-exist').subscribe(msg => {
              this.messageService.add({ severity: 'warn', detail: msg, life: 5000 });
            });
          } else if (data.existCodeOnas) {
            this.translate.get('error.msg-codeonas-exist').subscribe(msg => {
              this.messageService.add({ severity: 'warn', detail: msg, life: 5000 });
            });
          } else if (data.codeOnasInvalid) {
            this.translate.get('error.msg-codeonas-invalid').subscribe(msg => {
              this.messageService.add({ severity: 'error', detail: msg, life: 5000 });
            });
          } else {
            this.translate.get('succes.msg-compte-cree').subscribe(msg => {
              this.messageService.add({ severity: 'success', detail: msg, life: 10000 });
            });
            this.router.navigate(['/auth/login']);
          }
        }
      },
      error: () => {
        this.loading.set(false);
        this.translate.get('error.msg-err-creation-cmpt').subscribe(msg => {
          this.messageService.add({ severity: 'error', detail: msg, life: 5000 });
        });
      }
    });
  }

  goLogin() {
    this.router.navigate(['/auth/login']);
  }
}
