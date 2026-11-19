import { Component, OnInit, inject, signal, DestroyRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterModule } from '@angular/router';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { ButtonModule } from 'primeng/button';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { MessageService, ConfirmationService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { UserService } from '../../core/services/user.service';
import { AuthStore } from '../../core/auth/auth.store';
import { LanguageService } from '../../core/services/language.service';

@Component({
  selector: 'app-citoyen-detail',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    RouterModule,
    TranslateModule,
    ButtonModule,
    TagModule,
    TooltipModule,
    EmptyStateComponent
  ],
  template: `
    <div class="flex flex-col gap-8 p-6 lg:p-10 animate-fadein max-w-[1000px] mx-auto min-h-screen">
      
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
              <a routerLink="/citoyens" class="text-xs font-semibold text-onas-text-muted hover:text-onas-ui-text-accent transition-colors">
                {{ 'citoyens.title' | translate }}
              </a>
            </div>
          </li>
          <li aria-current="page">
            <div class="flex items-center">
              <i class="pi pi-chevron-right text-[10px] text-onas-text-muted mx-2 rtl:rotate-180"></i>
              <span class="text-xs font-semibold text-onas-text-title">
                {{ 'citoyens.detail_title' | translate }}
              </span>
            </div>
          </li>
        </ol>
      </nav>

      <!-- Page Header with simple Back button -->
      <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-4">
        <div>
          <h1 class="text-lg lg:text-xl font-black text-onas-text-title leading-tight">
            {{ 'citoyens.detail_title' | translate }}
          </h1>
          <p class="text-xs text-onas-text-muted font-medium mt-1">
            {{ 'citoyens.detail_subtitle' | translate }}
          </p>
        </div>
        <p-button 
          [label]="'admin.btn_back' | translate" 
          icon="pi pi-arrow-left" 
          [text]="true"
          severity="secondary" 
          routerLink="/citoyens"
          styleClass="rounded-xl font-bold px-4 py-2.5 text-xs border border-onas-border-card hover:bg-onas-ui-hover">
        </p-button>
      </div>

      <!-- SINGLE SIMPLE DETAILED CARD -->
      <div class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-6 lg:p-8 shadow-sm flex flex-col gap-8" *ngIf="user()">
        
        <!-- Header Section inside Card -->
        <div class="flex items-center gap-5 pb-6 border-b border-onas-border-subtle/20">
          <div class="w-16 h-16 rounded-2xl bg-onas-primary/10 border border-onas-primary/20 flex items-center justify-center font-black text-2xl text-onas-primary shadow-sm flex-shrink-0">
            {{ user().initials }}
          </div>
          <div class="flex flex-col min-w-0">
            <div class="flex items-center gap-3">
              <h2 class="text-lg font-black text-onas-text-title leading-tight truncate">{{ user().name }}</h2>
              <p-tag [severity]="getSeverity(user().status)" [value]="getStatusLabel(user().status)" styleClass="rounded-full px-2.5 py-0.5 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
            </div>
            <span class="text-xs text-onas-text-muted font-medium mt-1 truncate" dir="ltr">{{ user().email }}</span>
          </div>
        </div>

        <!-- Section 1: Informations personnelles (Modern Enterprise Property Grid) -->
        <div class="flex flex-col gap-5">
          <h3 class="text-[22px] font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2">
            <i class="pi pi-user text-sm text-onas-primary"></i>
            {{ 'citoyens.personal_info' | translate }}
          </h3>
          
          <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
            
            <!-- Nom complet -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'citoyens.field_fullname' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body select-all truncate">{{ user().name || '-' }}</span>
            </div>

            <!-- Email / Login -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'citoyens.email' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body select-all truncate" dir="ltr">{{ user().email || '-' }}</span>
            </div>

            <!-- Téléphone -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'citoyens.tel_pro' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body" dir="ltr">{{ user().phone || '-' }}</span>
            </div>

            <!-- Adresse -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'lbl_adresse_input' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body">{{ user().adress || '-' }}</span>
            </div>

            <!-- Référence / ID -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'citoyens.reference' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body" dir="ltr">{{ user().reference || '-' }}</span>
            </div>

            <!-- Type pièce d'identité -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'lbl_tpi_select' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body">{{ user().typePieceIdentite || '-' }}</span>
            </div>

            <!-- Numéro pièce d'identité -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'lbl_pi_select' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body" dir="ltr">{{ user().numPieceIdentite || '-' }}</span>
            </div>

            <!-- Date de création -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">{{ 'admin.created_at' | translate }}</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body" dir="ltr">{{ user().dateCreation || '-' }}</span>
            </div>

          </div>
        </div>

        <!-- Section 2: Actions disponibles (Endpoint requirement flags) -->
        <div class="flex flex-col gap-4 pt-2">
          <h3 class="text-[22px] font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2">
            <i class="pi pi-cog text-sm text-onas-primary"></i>
            {{ 'admin.actions_available' | translate }}
          </h3>
          
          <div class="flex flex-wrap gap-3">
            <!-- Action: Valider le compte (for statut "0") -->
            <p-button 
              *ngIf="user().status === '0'"
              [label]="'citoyens.action_validate' | translate" 
              icon="pi pi-check-circle" 
              severity="success" 
              [disabled]="loading() || actionInProgress()"
              (onClick)="validateAccount()"
              styleClass="rounded-xl font-bold text-xs py-3 px-6 border border-green-500/20 hover:bg-green-500/5">
            </p-button>

            <!-- Action: Réinitialiser le mot de passe (for statut "1" or "3") -->
            <p-button 
              *ngIf="user().status === '1' || user().status === '3'"
              [label]="'citoyens.action_reset_pwd' | translate" 
              icon="pi pi-key" 
              severity="info" 
              [outlined]="true"
              [disabled]="loading() || actionInProgress()"
              (onClick)="resetMdp()"
              styleClass="rounded-xl font-bold text-xs py-3 px-6 border border-sky-500/20 hover:bg-sky-500/5">
            </p-button>

            <!-- Action: Bloquer l'accès (for statut "1") -->
            <p-button 
              *ngIf="user().status === '1'"
              [label]="'citoyens.action_block' | translate" 
              icon="pi pi-ban" 
              severity="danger" 
              [outlined]="true"
              [disabled]="loading() || actionInProgress()"
              (onClick)="toggleBlockStatus('3')"
              styleClass="rounded-xl font-bold text-xs py-3 px-6 border border-red-500/20 hover:bg-red-500/5">
            </p-button>

            <!-- Action: Débloquer l'accès (for statut "3") -->
            <p-button 
              *ngIf="user().status === '3'"
              [label]="'citoyens.action_unblock' | translate" 
              icon="pi pi-check-circle" 
              severity="success" 
              [outlined]="true"
              [disabled]="loading() || actionInProgress()"
              (onClick)="toggleBlockStatus('1')"
              styleClass="rounded-xl font-bold text-xs py-3 px-6 border border-green-500/20 hover:bg-green-500/5">
            </p-button>
          </div>
        </div>

      </div>

      <!-- Empty State if User Not Found -->
      <div *ngIf="!user() && !loading()" class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-12 shadow-sm text-center">
        <app-empty-state
          [title]="'citoyens.no_data' | translate"
          [description]="'citoyens.no_data_desc' | translate"
          icon="pi pi-users">
        </app-empty-state>
      </div>
    </div>
  `
})
export class CitoyenDetailComponent implements OnInit {
  private readonly userService = inject(UserService);
  private readonly authStore = inject(AuthStore);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly languageService = inject(LanguageService);

  user = signal<any | null>(null);
  loading = signal(false);
  actionInProgress = signal(false);

  ngOnInit() {
    this.loadUser();
  }

  mapUserToDetailViewModel(user: any): any {
    const login = user.login || user.Login || '-';
    const name = user.name || user.Name || 'Sans Nom';
    const cin = user.numPieceIdentite || user.NumPieceIdentite || '-';
    const phone = user.telPro || user.TelPro || user.telMob || user.TelMob || user.telPers || user.TelPers || '-';
    const refVal = user.reference || user.Reference || user.idBase || user.IdBase || '-';
    const id = user.id || user._id || user.Id || '';

    let initials = 'C';
    if (name && name !== '-') {
      initials = name.split(' ').map((n: string) => n[0]).join('').substring(0, 2).toUpperCase();
    }

    return {
      id: id,
      idBase: user.idBase || user.IdBase || '-',
      reference: refVal,
      email: login,
      initials: initials,
      name: name,
      phone: phone,
      adress: user.adress || user.Adress || '-',
      typePieceIdentite: user.typePieceIdentite || user.TypePieceIdentite || '-',
      numPieceIdentite: cin,
      dateCreation: user.dateCreation || user.DateCreation || '-',
      status: user.statut || user.Statut || '0'
    };
  }

  loadUser() {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.router.navigate(['/citoyens']);
      return;
    }

    this.loading.set(true);
    this.userService.getUserById(id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (res) => {
        if (res && res.utilisateur) {
          this.user.set(this.mapUserToDetailViewModel(res.utilisateur));
        } else {
          this.user.set(null);
          this.messageService.add({
            severity: 'error',
            summary: this.translate.instant('lbl_error'),
            detail: 'Citoyen non trouvé'
          });
        }
      },
      error: (err) => {
        console.error('Failed to load citizen detail:', err);
        this.user.set(null);
      }
    });
  }

  validateAccount() {
    const targetUser = this.user();
    if (!targetUser || this.actionInProgress()) return;

    this.confirmationService.confirm({
      message: this.translate.instant('citoyens.confirm_validate_msg'),
      header: this.translate.instant('citoyens.confirm_validate_title'),
      icon: 'pi pi-exclamation-triangle',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.translate.instant('btn_valider'),
        severity: 'success'
      },
      accept: () => {
        this.actionInProgress.set(true);
        this.loading.set(true);

        this.userService.changerStatut(targetUser.id, targetUser.email, '1').pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.loading.set(false);
            this.actionInProgress.set(false);
          })
        ).subscribe({
          next: (res) => {
            if (res) {
              this.messageService.add({
                severity: 'success',
                summary: this.translate.instant('lbl_success'),
                detail: this.translate.instant('citoyens.msg_validate_success'),
                life: 5000
              });
              this.loadUser();
            } else {
              this.messageService.add({
                severity: 'error',
                summary: this.translate.instant('lbl_error'),
                detail: "L'opération a échoué.",
                life: 5000
              });
            }
          },
          error: (err) => {
            console.error('Failed to validate citizen account:', err);
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: "Une erreur est survenue lors de la validation.",
              life: 5000
            });
          }
        });
      }
    });
  }

  resetMdp() {
    const targetUser = this.user();
    if (!targetUser || this.actionInProgress()) return;

    this.confirmationService.confirm({
      message: this.translate.instant('citoyens.confirm_reset_msg'),
      header: this.translate.instant('citoyens.confirm_reset_title'),
      icon: 'pi pi-exclamation-triangle',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.translate.instant('btn_valider'),
        severity: 'primary'
      },
      accept: () => {
        this.actionInProgress.set(true);
        this.loading.set(true);

        const adminLogin = this.authStore.user()?.login || 'admin';
        const payload = {
          administrateur: { Login: adminLogin },
          utilisateur: { Login: targetUser.email }
        };

        this.userService.resetPassword(payload).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.loading.set(false);
            this.actionInProgress.set(false);
          })
        ).subscribe({
          next: (res) => {
            if (res && res.success) {
              if (res.emailSent) {
                this.messageService.add({
                  severity: 'success',
                  summary: this.translate.instant('lbl_success'),
                  detail: this.translate.instant('citoyens.msg_reset_success_mail_sent'),
                  life: 8000
                });
              } else if (res.passwordReset) {
                this.messageService.add({
                  severity: 'warn',
                  summary: this.translate.instant('lbl_warning') || 'Attention',
                  detail: this.translate.instant('citoyens.msg_reset_warn_mail_failed'),
                  life: 8000
                });
              } else {
                this.messageService.add({
                  severity: 'error',
                  summary: this.translate.instant('lbl_error'),
                  detail: this.translate.instant('citoyens.msg_reset_error'),
                  life: 5000
                });
              }
            } else {
              this.messageService.add({
                severity: 'error',
                summary: this.translate.instant('lbl_error'),
                detail: (res && res.message) || this.translate.instant('citoyens.msg_reset_error'),
                life: 5000
              });
            }
          },
          error: (err) => {
            console.error('Failed to reset citizen password:', err);
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: this.translate.instant('citoyens.msg_reset_error'),
              life: 5000
            });
          }
        });
      }
    });
  }

  toggleBlockStatus(targetStatus: string) {
    const targetUser = this.user();
    if (!targetUser || this.actionInProgress()) return;

    const isBlocking = targetStatus === '3';
    const messageKey = isBlocking ? 'citoyens.confirm_block_msg' : 'citoyens.confirm_unblock_msg';
    const headerKey = isBlocking ? 'citoyens.confirm_block_title' : 'citoyens.confirm_unblock_title';

    this.confirmationService.confirm({
      message: this.translate.instant(messageKey),
      header: this.translate.instant(headerKey),
      icon: 'pi pi-exclamation-triangle',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.translate.instant('btn_valider'),
        severity: isBlocking ? 'danger' : 'success'
      },
      accept: () => {
        this.actionInProgress.set(true);
        this.loading.set(true);

        this.userService.changerStatut(targetUser.id, targetUser.email, targetStatus).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.loading.set(false);
            this.actionInProgress.set(false);
          })
        ).subscribe({
          next: (res) => {
            if (res) {
              const successKey = isBlocking ? 'citoyens.msg_block_success' : 'citoyens.msg_unblock_success';
              this.messageService.add({
                severity: 'success',
                summary: this.translate.instant('lbl_success'),
                detail: this.translate.instant(successKey),
                life: 5000
              });
              this.loadUser();
            } else {
              this.messageService.add({
                severity: 'error',
                summary: this.translate.instant('lbl_error'),
                detail: "L'opération a échoué.",
                life: 5000
              });
            }
          },
          error: (err) => {
            console.error('Failed to change citizen status:', err);
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: "Une erreur est survenue lors de l'opération.",
              life: 5000
            });
          }
        });
      }
    });
  }

  isAr(): boolean {
    return this.languageService.currentLang() === 'ar';
  }

  getSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case '1':
        return 'success';
      case '0':
        return 'warn';
      case '3':
        return 'danger';
      default:
        return 'info';
    }
  }

  getStatusLabel(status: string): string {
    switch (status) {
      case '1':
        return this.translate.instant('citoyens.status_active_label');
      case '0':
        return this.translate.instant('citoyens.status_waiting_label');
      case '3':
        return this.translate.instant('citoyens.status_blocked_label');
      default:
        return '-';
    }
  }
}
