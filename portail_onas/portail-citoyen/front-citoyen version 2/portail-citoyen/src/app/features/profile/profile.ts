import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, ReactiveFormsModule, FormBuilder, Validators } from '@angular/forms';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { InputTextModule } from 'primeng/inputtext';
import { ButtonModule } from 'primeng/button';
import { PasswordModule } from 'primeng/password';
import { MessageModule } from 'primeng/message';
import { ToastModule } from 'primeng/toast';
import { CardModule } from 'primeng/card';
import { DividerModule } from 'primeng/divider';
import { MessageService } from 'primeng/api';
import { AuthStore } from '../../core/auth/auth.store';
import { UserService } from './services/user.service';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { AppFloatingConfigurator } from '../../core/layout/component/app.floatingconfigurator';

@Component({
    selector: 'app-profile',
    standalone: true,
    imports: [
        CommonModule,
        FormsModule,
        ReactiveFormsModule,
        TranslateModule,
        InputTextModule,
        ButtonModule,
        PasswordModule,
        MessageModule,
        ToastModule,
        CardModule,
        DividerModule,
        PageHeaderComponent
    ],
    template: `
        <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1200px] mx-auto min-h-screen">
            <app-page-header 
                [title]="'profile.title' | translate" 
                [subtitle]="'profile.subtitle' | translate" />

            <div class="grid grid-cols-12 gap-8">
                <!-- Personal Info Section -->
                <div class="col-span-12 lg:col-span-7">
                    <p-card [header]="'profile.personal_info' | translate" styleClass="h-full shadow-lg border-round-xl">
                        <form [formGroup]="profileForm" (ngSubmit)="onUpdateProfile()" class="flex flex-col gap-4 mt-2">
                            <div class="flex flex-col gap-2">
                                <label for="name" class="font-semibold">{{ 'profile.fields.name' | translate }}</label>
                                <input pInputText id="name" formControlName="name" class="w-full" [placeholder]="'profile.fields.name_placeholder' | translate" />
                                @if (profileForm.get('name')?.invalid && profileForm.get('name')?.dirty) {
                                    <small class="text-red-500">{{ 'err_nom_input' | translate }}</small>
                                }
                            </div>

                            <div class="flex flex-col gap-2">
                                <label for="email" class="font-semibold">{{ 'profile.fields.email' | translate }}</label>
                                <input pInputText id="email" formControlName="email" class="w-full opacity-70" readonly />
                            </div>

                            <div class="flex flex-col gap-2">
                                <label for="tel" class="font-semibold">{{ 'profile.fields.phone' | translate }}</label>
                                <input pInputText 
                                    id="tel" 
                                    formControlName="tel" 
                                    class="w-full"
                                    autocomplete="tel"
                                    inputmode="numeric"
                                    maxlength="10"
                                    (input)="onPhoneInput($event)" />
                                @if (profileForm.get('tel')?.invalid && profileForm.get('tel')?.dirty) {
                                    <small class="text-red-500">{{ 'err_phone_input' | translate }}</small>
                                }
                            </div>

                            <div class="flex flex-col gap-2">
                                <label for="adresse" class="font-semibold">{{ 'profile.fields.address' | translate }}</label>
                                <input pInputText id="adresse" formControlName="adresse" class="w-full" />
                            </div>

                            <div class="flex justify-end mt-4">
                                <p-button 
                                    type="submit" 
                                    [label]="'btn_valider' | translate" 
                                    [loading]="loadingProfile()" 
                                    [disabled]="profileForm.invalid"
                                    icon="pi pi-check" 
                                    severity="primary" />
                            </div>
                        </form>
                    </p-card>
                </div>

                <!-- Security / Password Section -->
                <div class="col-span-12 lg:col-span-5">
                    <p-card [header]="'profile.security' | translate" styleClass="h-full shadow-lg border-round-xl">
                        <form [formGroup]="passwordForm" (ngSubmit)="onUpdatePassword()" class="flex flex-col gap-4 mt-2">
                            <div class="flex flex-col gap-2">
                                <label for="current_password" class="font-semibold">{{ 'profile.fields.current_password' | translate }}</label>
                                <p-password 
                                    id="current_password" 
                                    formControlName="currentMdp" 
                                    [toggleMask]="true" 
                                    [feedback]="false"
                                    styleClass="w-full" 
                                    inputStyleClass="w-full"
                                    [placeholder]="'profile.fields.current_password' | translate" />
                                @if (passwordForm.get('currentMdp')?.invalid && passwordForm.get('currentMdp')?.dirty) {
                                    <small class="text-red-500">{{ 'err_mdp_required' | translate }}</small>
                                }
                            </div>

                            <div class="flex flex-col gap-2">
                                <label for="new_password" class="font-semibold">{{ 'profile.fields.new_password' | translate }}</label>
                                <p-password 
                                    id="new_password" 
                                    formControlName="mdp" 
                                    [toggleMask]="true" 
                                    styleClass="w-full" 
                                    inputStyleClass="w-full"
                                    [placeholder]="'profile.fields.new_password' | translate" />
                                @if (passwordForm.get('mdp')?.hasError('required') && passwordForm.get('mdp')?.dirty) {
                                    <small class="text-red-500">{{ 'err_mdp_required' | translate }}</small>
                                }
                                @if (passwordForm.get('mdp')?.hasError('pattern') && passwordForm.get('mdp')?.dirty) {
                                    <small class="text-red-500">{{ 'err_mdp_input' | translate }}</small>
                                }
                                @if (passwordForm.hasError('sameAsCurrent') && passwordForm.get('mdp')?.dirty) {
                                    <small class="text-red-500">{{ 'err_mdp_same' | translate }}</small>
                                }
                            </div>

                            <div class="flex flex-col gap-2">
                                <label for="confirm_password" class="font-semibold">{{ 'profile.fields.confirm_password' | translate }}</label>
                                <p-password 
                                    id="confirm_password" 
                                    formControlName="confirmMdp" 
                                    [toggleMask]="true" 
                                    [feedback]="false"
                                    styleClass="w-full" 
                                    inputStyleClass="w-full"
                                    [placeholder]="'profile.fields.confirm_password' | translate" />
                                @if (passwordForm.get('confirmMdp')?.hasError('required') && passwordForm.get('confirmMdp')?.dirty) {
                                    <small class="text-red-500">{{ 'err_mdp_required' | translate }}</small>
                                }
                                @if (passwordForm.hasError('mismatch') && passwordForm.get('confirmMdp')?.dirty) {
                                    <small class="text-red-500">{{ 'err_mdp2_input' | translate }}</small>
                                }
                            </div>

                            <div class="flex justify-end mt-4">
                                <p-button 
                                    type="submit" 
                                    [label]="'lbl_changer_mdp' | translate" 
                                    [loading]="loadingPassword()" 
                                    [disabled]="passwordForm.invalid"
                                    icon="pi pi-lock" 
                                    severity="secondary" />
                            </div>
                        </form>
                    </p-card>
                </div>
            </div>
        </div>
    `
})
export class Profile implements OnInit {
    private readonly fb = inject(FormBuilder);
    private readonly authStore = inject(AuthStore);
    private readonly userService = inject(UserService);
    private readonly messageService = inject(MessageService);
    private readonly translate = inject(TranslateService);

    protected readonly loadingProfile = signal(false);
    protected readonly loadingPassword = signal(false);

    protected profileForm = this.fb.group({
        name: ['', [Validators.required, Validators.maxLength(200)]],
        email: [{ value: '', disabled: true }],
        tel: ['', [Validators.pattern(/^\d{2} \d{3} \d{3}$/)]],
        adresse: ['']
    });

    protected passwordForm = this.fb.group({
        currentMdp: ['', [Validators.required]],
        mdp: ['', [Validators.required, Validators.pattern(/(?=.*\d)(?=.*[a-z])(?=.*[A-Z]).{8,}/)]],
        confirmMdp: ['', [Validators.required]]
    }, { validators: [this.passwordMatchValidator, this.passwordDifferentValidator] });

    ngOnInit() {
        const user = this.authStore.user();
        if (user) {
            const userObj = user as any;
            const resolvedFullName = (user.name || '').trim() ||
                [(userObj.fName || userObj.FName || userObj.firstName || userObj.prenom || '').trim(), 
                 (userObj.lName || userObj.LName || userObj.lastName || userObj.nom || '').trim()]
                    .filter(Boolean)
                    .join(' ')
                    .trim() ||
                '';

            this.profileForm.patchValue({
                name: resolvedFullName,
                email: user.login || '',
                tel: this.formatPhone(user.telPro || ''),
                adresse: user.adress || ''
            });
        }
    }

    formatPhone(val: string): string {
        const raw = val.replace(/\D/g, '').substring(0, 8);
        if (raw.length <= 2) {
            return raw;
        } else if (raw.length <= 5) {
            return `${raw.substring(0, 2)} ${raw.substring(2)}`;
        } else {
            return `${raw.substring(0, 2)} ${raw.substring(2, 5)} ${raw.substring(5)}`;
        }
    }

    onPhoneInput(event: any) {
        const input = event.target;
        const formatted = this.formatPhone(input.value);
        input.value = formatted;
        this.profileForm.patchValue({ tel: formatted }, { emitEvent: false });
    }

    private passwordMatchValidator(g: any) {
        const mdp = g.get('mdp')?.value;
        const confirmMdp = g.get('confirmMdp')?.value;
        return mdp === confirmMdp ? null : { mismatch: true };
    }

    private passwordDifferentValidator(g: any) {
        const currentMdp = g.get('currentMdp')?.value;
        const mdp = g.get('mdp')?.value;
        return currentMdp && mdp && currentMdp === mdp ? { sameAsCurrent: true } : null;
    }

    onUpdateProfile() {
        if (this.profileForm.invalid) return;

        this.loadingProfile.set(true);
        const currentUser = this.authStore.user();
        const nameVal = (this.profileForm.value.name || '').trim();

        const updatedUser: any = {
            ...currentUser,
            name: nameVal,
            telPro: (this.profileForm.value.tel || '').replace(/\s+/g, ''),
            adress: this.profileForm.value.adresse
        };

        this.userService.updateProfile(updatedUser as any).subscribe({
            next: () => {
                this.loadingProfile.set(false);
                this.messageService.add({
                    severity: 'success',
                    summary: this.translate.instant('lbl_success'),
                    detail: this.translate.instant('profile.update_success')
                });
                // Update local store
                if (currentUser) {
                    this.authStore.setSession(this.authStore.token()!, updatedUser as any);
                }
            },
            error: () => {
                this.loadingProfile.set(false);
                this.messageService.add({
                    severity: 'error',
                    summary: this.translate.instant('lbl_error'),
                    detail: this.translate.instant('profile.update_error')
                });
            }
        });
    }

    onUpdatePassword() {
        if (this.passwordForm.invalid) return;

        this.loadingPassword.set(true);
        const currentUser = this.authStore.user();
        const updatedUser = {
            ...currentUser,
            currentMdp: this.passwordForm.value.currentMdp,
            mdp: this.passwordForm.value.mdp
        };

        this.userService.updatePassword(updatedUser as any).subscribe({
            next: () => {
                this.loadingPassword.set(false);
                this.passwordForm.reset();
                this.messageService.add({
                    severity: 'success',
                    summary: this.translate.instant('lbl_success'),
                    detail: this.translate.instant('profile.password_success')
                });
            },
            error: (err) => {
                this.loadingPassword.set(false);
                const genericFallback = this.translate.instant('profile.password_error');
                const apiMessage =
                    err?.error?.message ||
                    err?.error?.detail ||
                    err?.message ||
                    genericFallback;
                this.messageService.add({
                    severity: 'error',
                    summary: this.translate.instant('lbl_error'),
                    detail: apiMessage
                });
            }
        });
    }
}
