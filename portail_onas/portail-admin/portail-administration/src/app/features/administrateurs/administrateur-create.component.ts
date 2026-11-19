import { Component, inject, signal, DestroyRef, OnInit, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormBuilder, FormsModule, ReactiveFormsModule, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router, RouterModule, ActivatedRoute } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { SelectModule } from 'primeng/select';
import { CheckboxModule } from 'primeng/checkbox';
import { PasswordModule } from 'primeng/password';
import { InputTextModule } from 'primeng/inputtext';
import { MessageModule } from 'primeng/message';
import { MessageService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { AdministrateurService } from '../../core/services/administrateur.service';
import { LanguageService } from '../../core/services/language.service';

@Component({
  selector: 'app-administrateur-create',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    ReactiveFormsModule,
    RouterModule,
    TranslateModule,
    ButtonModule,
    SelectModule,
    CheckboxModule,
    PasswordModule,
    InputTextModule,
    MessageModule
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[800px] mx-auto min-h-0" [dir]="isAr() ? 'rtl' : 'ltr'">

      <!-- Breadcrumb -->
      <nav class="flex mb-2" aria-label="Breadcrumb">
        <ol class="inline-flex items-center space-x-1 md:space-x-2 rtl:space-x-reverse">
          <li class="inline-flex items-center">
            <a routerLink="/dashboard" class="inline-flex items-center text-xs font-semibold text-onas-text-muted hover:text-onas-ui-text-accent transition-colors">
              <i class="pi pi-home me-2"></i>
              {{ 'common.home' | translate }}
            </a>
          </li>
          <li>
            <div class="flex items-center">
              <i class="pi pi-chevron-right text-[10px] text-onas-text-muted mx-2 rtl:rotate-180"></i>
              <a routerLink="/administrateurs" class="text-xs font-semibold text-onas-text-muted hover:text-onas-ui-text-accent transition-colors">
                {{ 'admin.title' | translate }}
              </a>
            </div>
          </li>
          <li aria-current="page">
            <div class="flex items-center">
              <i class="pi pi-chevron-right text-[10px] text-onas-text-muted mx-2 rtl:rotate-180"></i>
              <span class="text-xs font-semibold text-onas-text-title">
                {{ (isEditMode() ? 'admin.edit' : 'admin.btn_add') | translate }}
              </span>
            </div>
          </li>
        </ol>
      </nav>

      <!-- Page Header -->
      <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-4">
        <div class="flex flex-col gap-1">
          <h1 class="text-xl font-bold text-onas-text-title">
            {{ (isEditMode() ? 'admin.edit_title' : 'admin.add_title') | translate }}
          </h1>
          <p class="text-xs text-onas-text-muted font-medium">
            {{ (isEditMode() ? 'admin.edit_title' : 'admin.add_subtitle') | translate }}
          </p>
        </div>
        <p-button 
          [label]="'lnk_retour' | translate" 
          icon="pi pi-arrow-left" 
          [text]="true" 
          severity="secondary" 
          [routerLink]="isEditMode() ? ['/administrateurs', adminId()] : ['/administrateurs']"
          styleClass="rounded-xl font-bold text-xs px-4 py-2">
        </p-button>
      </div>

      <!-- Loading state / skeleton -->
      @if (loading()) {
        <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-8 flex flex-col gap-6 items-center justify-center min-h-[300px] shadow-sm animate-fadein">
          <i class="pi pi-spin pi-spinner text-3xl text-onas-primary"></i>
          <span class="text-xs font-semibold text-onas-text-muted">
            {{ (isAr() ? 'جاري تحميل البيانات...' : 'Chargement des données...') }}
          </span>
        </div>
      } @else {
        <!-- Creation Form -->
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 md:p-8 shadow-sm flex flex-col gap-6 animate-fadein">

        <!-- Identifiant Base -->
        <div class="flex flex-col gap-2">
          <label for="idBase" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.id_base' | translate }}*</label>
          <input 
            id="idBase" 
            pInputText 
            type="text" 
            formControlName="idBase" 
            [placeholder]="'admin.id_base' | translate" 
            class="w-full rounded-xl border border-onas-border-card text-xs px-4 py-3 font-semibold text-onas-text-body bg-transparent" />
          @if (isInvalid('idBase')) {
            <p-message severity="error" size="small" variant="simple">
              Identifiant est obligatoire
            </p-message>
          }
        </div>

        <!-- Nom Utilisateur -->
        <div class="flex flex-col gap-2">
          <label for="userName" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.user_name' | translate }}*</label>
          <input 
            id="userName" 
            pInputText 
            type="text" 
            formControlName="userName" 
            [placeholder]="'admin.user_name' | translate" 
            class="w-full rounded-xl border border-onas-border-card text-xs px-4 py-3 font-semibold text-onas-text-body bg-transparent" />
          @if (isInvalid('userName')) {
            <p-message severity="error" size="small" variant="simple">
              Nom d'utilisateur est obligatoire
            </p-message>
          }
        </div>

        <!-- Login -->
        <div class="flex flex-col gap-2">
          <label for="login" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.email' | translate }}*</label>
          <input 
            id="login" 
            pInputText 
            type="text" 
            formControlName="login" 
            [placeholder]="'admin.email' | translate" 
            class="w-full rounded-xl border border-onas-border-card text-xs px-4 py-3 font-semibold text-onas-text-body bg-transparent" />
          @if (isInvalid('login')) {
            <p-message severity="error" size="small" variant="simple">
              Login est obligatoire
            </p-message>
          }
        </div>

        <!-- Password and Confirm Password (only in create mode) -->
        <ng-container *ngIf="!isEditMode()">
          <!-- Password -->
          <div class="flex flex-col gap-2">
            <label for="password" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.password' | translate }}*</label>
            <p-password 
              id="password" 
              formControlName="password" 
              [placeholder]="'••••••••'" 
              [toggleMask]="true"
              [feedback]="false" 
              styleClass="w-full" 
              inputStyleClass="w-full rounded-xl border border-onas-border-card text-xs px-4 py-3 font-semibold text-onas-text-body bg-transparent">
            </p-password>
            @if (isInvalid('password')) {
              <p-message severity="error" size="small" variant="simple">
                Mot de passe est obligatoire (au moins 6 caractères)
              </p-message>
            }
          </div>

          <!-- Password Confirmation -->
          <div class="flex flex-col gap-2">
            <label for="confirmPassword" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.confirm_password' | translate }}*</label>
            <p-password 
              id="confirmPassword" 
              formControlName="confirmPassword" 
              [placeholder]="'••••••••'" 
              [toggleMask]="true"
              [feedback]="false" 
              styleClass="w-full" 
              inputStyleClass="w-full rounded-xl border border-onas-border-card text-xs px-4 py-3 font-semibold text-onas-text-body bg-transparent">
            </p-password>
            @if (form.errors?.['passwordsMismatch'] && (form.get('confirmPassword')?.touched || form.get('confirmPassword')?.dirty)) {
              <p-message severity="error" size="small" variant="simple">
                {{ 'admin.err_passwords_mismatch' | translate }}
              </p-message>
            }
          </div>
        </ng-container>

        <!-- Roles Selection -->
        <div class="flex flex-col gap-3">
          <label class="text-[11px] font-bold text-onas-text-title">{{ 'admin.roles_label' | translate }}*</label>
          <div class="grid grid-cols-1 sm:grid-cols-2 gap-4">
            @for (role of roleList; track role.value) {
              <label class="flex items-center gap-3 p-3 rounded-lg border border-onas-border-card hover:bg-onas-ui-hover cursor-pointer transition-colors">
                <p-checkbox 
                  [value]="role.value" 
                  [formControl]="form.controls.roles"
                  binary="false" 
                  styleClass="w-5 h-5">
                </p-checkbox>
                <span class="text-xs font-semibold text-onas-text-body">{{ role.labelKey | translate }}</span>
              </label>
            }
          </div>
          @if (isInvalid('roles')) {
            <p-message severity="error" size="small" variant="simple">
              {{ 'admin.err_select_role' | translate }}
            </p-message>
          }
        </div>

        <!-- Statut selection -->
        <div class="flex flex-col gap-2">
          <label for="statut" class="text-[11px] font-bold text-onas-text-title">{{ 'admin.status_label' | translate }}*</label>
          <p-select 
            id="statut" 
            [options]="statusOptions" 
            optionLabel="labelKey" 
            optionValue="value" 
            formControlName="statut" 
            styleClass="w-full rounded-xl border border-onas-border-card text-xs font-semibold text-onas-text-body"
            appendTo="body">
            <ng-template pTemplate="selectedItem" let-selectedOption>
              <div class="flex items-center justify-start w-full mt-1">
                {{ selectedOption.labelKey | translate }}
              </div>
            </ng-template>
            <ng-template pTemplate="item" let-option>
              {{ option.labelKey | translate }}
            </ng-template>
          </p-select>
        </div>

        <!-- Action buttons -->
        <div class="flex items-center justify-end gap-3 pt-6 border-t border-onas-border-subtle/30 mt-4">
          <p-button 
            [label]="'btn_annuler' | translate" 
            icon="pi pi-times" 
            severity="secondary" 
            [text]="true" 
            [disabled]="submitting()"
            [routerLink]="isEditMode() ? ['/administrateurs', adminId()] : ['/administrateurs']"
            styleClass="rounded-xl font-bold text-xs px-6 py-3 border border-onas-border-card transition-colors hover:bg-onas-ui-hover">
          </p-button>
          <p-button 
            [label]="isEditMode() ? (isAr() ? 'حفظ التعديلات' : 'Enregistrer les modifications') : ('admin.btn_save' | translate)" 
            icon="pi pi-check" 
            severity="primary" 
            [raised]="true" 
            [disabled]="form.invalid || submitting()"
            [loading]="submitting()"
            type="submit"
            styleClass="rounded-xl font-bold text-xs px-8 py-3 transition-shadow hover:shadow-md">
          </p-button>
        </div>
      </form>
      }
    </div>
  `,
  styles: [`
    :host ::ng-deep .p-password input {
      width: 100% !important;
    }
  `]
})
export class AdministrateurCreateComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly adminService = inject(AdministrateurService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private readonly messageService = inject(MessageService);
  private readonly languageService = inject(LanguageService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly cdr = inject(ChangeDetectorRef);

  submitting = signal(false);
  loading = signal(false);
  isEditMode = signal(false);
  adminId = signal<string | null>(null);
  rawObjectId = signal<string | null>(null);

  readonly statusOptions = [
    { labelKey: 'admin.status_active', value: '1' },
    { labelKey: 'admin.status_inactive', value: '0' }
  ];

  readonly roleList = [
    { labelKey: 'admin.roles.super_admin', value: '1' },
    { labelKey: 'admin.roles.citoyens', value: '2' },
    { labelKey: 'admin.roles.demandes', value: '3' },
    { labelKey: 'admin.roles.paiements', value: '4' },
    { labelKey: 'admin.roles.notifications', value: '5' },
    { labelKey: 'admin.roles.supervision', value: '7' }
  ];

  readonly form = this.fb.nonNullable.group({
    idBase: ['', [Validators.required]],
    userName: ['', [Validators.required]],
    login: ['', [Validators.required]],
    password: ['', [Validators.required, Validators.minLength(6)]],
    confirmPassword: ['', [Validators.required]],
    roles: this.fb.nonNullable.control<string[]>([], [Validators.required]),
    statut: ['1', [Validators.required]]
  }, { validators: this.passwordMatchValidator.bind(this) });

  ngOnInit() {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.isEditMode.set(true);
      this.adminId.set(id);
      
      // Password is not required in edit mode
      this.form.get('password')?.clearValidators();
      this.form.get('password')?.updateValueAndValidity();
      this.form.get('confirmPassword')?.clearValidators();
      this.form.get('confirmPassword')?.updateValueAndValidity();
      
      // idBase is read-only in edit mode
      this.form.get('idBase')?.disable();
      
      this.loading.set(true);
      this.loadAdminData(id);
      this.cdr.markForCheck();
    }
  }

  objectIdToHexString(idObj: any): string | null {
    if (!idObj) return null;
    if (typeof idObj === 'string') {
      return /^[0-9a-fA-F]{24}$/.test(idObj) ? idObj : null;
    }
    
    try {
      const timestampHex = idObj.timestamp.toString(16).padStart(8, '0');
      const machineVal = idObj.machine & 0xFFFFFF;
      const machineHex = machineVal.toString(16).padStart(6, '0');
      const pidVal = idObj.pid & 0xFFFF;
      const pidHex = pidVal.toString(16).padStart(4, '0');
      const incrementVal = idObj.increment & 0xFFFFFF;
      const incrementHex = incrementVal.toString(16).padStart(6, '0');
      
      const hex = timestampHex + machineHex + pidHex + incrementHex;
      if (hex.length === 24) {
        return hex;
      }
    } catch (e) {
      console.error('Error parsing ObjectId object:', e);
    }
    return null;
  }

  loadAdminData(id: string) {
    this.loading.set(true);
    this.adminService.listAll().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => {
        this.loading.set(false);
        this.cdr.markForCheck();
      })
    ).subscribe({
      next: (data) => {
        const list = Array.isArray(data) ? data : [];
        const found = list.find(u => (u.idBase || u.IdBase || u.login || u.Login) === id);
        if (found) {
          const rawIdStr = this.objectIdToHexString(found.id || found.Id);
          this.rawObjectId.set(rawIdStr);

          const rolesList = found.roles || found.Roles || [];
          const rolesArray = Array.isArray(rolesList) ? rolesList : (typeof rolesList === 'string' ? [rolesList] : []);

          const formValue = {
            idBase: found.idBase || found.IdBase || '',
            userName: found.userName || found.UserName || '',
            login: found.login || found.Login || '',
            roles: rolesArray,
            statut: found.statut || found.Statut || '1'
          };

          this.form.patchValue(formValue);
          this.cdr.markForCheck();
        } else {
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'خطأ' : 'Erreur',
            detail: this.isAr() ? 'المشرف غير موجود' : 'Administrateur non trouvé.',
            life: 5000
          });
          this.router.navigate(['/administrateurs']);
        }
      },
      error: (err) => {
        console.error('Failed to load administrator data:', err);
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ' : 'Erreur',
          detail: this.isAr() ? 'فشل تحميل بيانات المشرف' : 'Erreur lors du chargement des données de l\'administrateur.',
          life: 5000
        });
        this.router.navigate(['/administrateurs']);
      }
    });
  }

  passwordMatchValidator(control: AbstractControl): ValidationErrors | null {
    if (this.isEditMode && this.isEditMode()) {
      return null;
    }
    const password = control.get('password')?.value;
    const confirmPassword = control.get('confirmPassword')?.value;
    if (password && confirmPassword && password !== confirmPassword) {
      return { passwordsMismatch: true };
    }
    return null;
  }

  isAr(): boolean {
    return this.languageService.currentLang() === 'ar';
  }

  isInvalid(controlName: string): boolean {
    const control = this.form.get(controlName);
    return !!(control && control.invalid && (control.touched || control.dirty));
  }

  onSubmit() {
    if (this.form.invalid) return;

    this.submitting.set(true);

    const values = this.form.getRawValue();

    if (this.isEditMode()) {
      const payload = {
        id: this.rawObjectId() || this.adminId() || '',
        userName: (values.userName || '').trim(),
        login: (values.login || '').trim().toLowerCase(),
        roles: values.roles || [],
        statut: values.statut || '1'
      };

      this.adminService.update(this.adminId()!, payload).pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false))
      ).subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: this.isAr() ? 'نجاح' : 'Succès',
            detail: this.isAr() ? 'تم تعديل حساب المشرف بنجاح.' : 'Le compte administrateur a été modifié avec succès.',
            life: 5000
          });
          this.router.navigate(['/administrateurs', this.adminId()]);
        },
        error: (err) => {
          console.error('Failed to update administrator:', err);
          let detailMsg = this.isAr() ? 'فشل في تعديل الحساب' : 'Impossible de modifier le compte administrateur';
          if (err.status === 409) {
            detailMsg = this.isAr() 
              ? 'المشرف أو اسم الدخول موجود بالفعل' 
              : 'Un administrateur avec ce login existe déjà.';
          }
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'خطأ' : 'Erreur',
            detail: detailMsg,
            life: 5000
          });
        }
      });
    } else {
      const payload = {
        idBase: (values.idBase || '').trim(),
        userName: (values.userName || '').trim(),
        login: (values.login || '').trim().toLowerCase(),
        password: values.password || '',
        roles: values.roles || [],
        statut: values.statut || '1'
      };

      this.adminService.create(payload).pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.submitting.set(false))
      ).subscribe({
        next: () => {
          this.messageService.add({
            severity: 'success',
            summary: this.isAr() ? 'نجاح' : 'Succès',
            detail: this.translate.instant('admin.msg_admin_created'),
            life: 5000
          });
          this.router.navigate(['/administrateurs']);
        },
        error: (err) => {
          console.error('Failed to create administrator:', err);
          let detailMsg = this.isAr() ? 'فشل في إنشاء الحساب' : 'Impossible de créer le compte administrateur';
          if (err.status === 409) {
            detailMsg = this.isAr() 
              ? 'المشرف أو اسم الدخول موجود بالفعل' 
              : 'Un administrateur avec cet identifiant ou ce login existe déjà.';
          }
          this.messageService.add({
            severity: 'error',
            summary: this.isAr() ? 'خطأ' : 'Erreur',
            detail: detailMsg,
            life: 5000
          });
        }
      });
    }
  }
}
