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
import { AdministrateurService } from '../../core/services/administrateur.service';
import { LanguageService } from '../../core/services/language.service';

@Component({
  selector: 'app-administrateur-detail',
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
              <a routerLink="/administrateurs" class="text-xs font-semibold text-onas-text-muted hover:text-onas-ui-text-accent transition-colors">
                {{ 'admin.title' | translate }}
              </a>
            </div>
          </li>
          <li aria-current="page">
            <div class="flex items-center">
              <i class="pi pi-chevron-right text-[10px] text-onas-text-muted mx-2 rtl:rotate-180"></i>
              <span class="text-xs font-semibold text-onas-text-title">
                {{ 'admin.detail_title' | translate }}
              </span>
            </div>
          </li>
        </ol>
      </nav>

      <!-- Page Header with simple Back button -->
      <div class="flex items-center justify-between border-b border-onas-border-subtle/30 pb-4">
        <div>
          <h1 class="text-lg lg:text-xl font-black text-onas-text-title leading-tight">
            {{ 'admin.detail_title' | translate }}
          </h1>
          <p class="text-xs text-onas-text-muted font-medium mt-1">
            Visualisation des propriétés réelles de l'administrateur
          </p>
        </div>
        <p-button 
          [label]="'admin.btn_back' | translate" 
          icon="pi pi-arrow-left" 
          [text]="true"
          severity="secondary" 
          routerLink="/administrateurs"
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
              <p-tag [severity]="getSeverity(user().status)" [value]="user().status" styleClass="rounded-full px-2.5 py-0.5 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
            </div>
            <span class="text-xs text-onas-text-muted font-medium mt-1 truncate">{{ user().email }}</span>
          </div>
        </div>

        <!-- Section 1: Informations du compte (Modern Enterprise Property Grid) -->
        <div class="flex flex-col gap-5">
          <h3 class="text-[22px] font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2">
            <i class="pi pi-user text-sm text-onas-primary"></i>
            {{ 'admin.compte_info' | translate }}
          </h3>
          
          <div class="grid grid-cols-1 md:grid-cols-2 gap-4">
            
            <!-- Prop 1: IDBase -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">IDBase</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body select-all truncate">{{ user().id || '-' }}</span>
            </div>

            <!-- Prop 2: Login -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">Login</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body select-all truncate">{{ user().email || '-' }}</span>
            </div>

            <!-- Prop 3: Username -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">Username</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body">{{ user().name || '-' }}</span>
            </div>

            <!-- Prop 4: Status -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">Status</span>
              <div class="flex items-center mt-1">
                <p-tag [severity]="getSeverity(user().status)" [value]="user().status" styleClass="rounded-full px-3 py-0.5 font-bold uppercase text-[9px] tracking-wider shadow-sm"></p-tag>
              </div>
            </div>

            <!-- Prop 5: Roles (Chips view) -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">Roles</span>
              <div class="flex flex-wrap gap-1.5 mt-1" *ngIf="user().roles && user().roles.length > 0">
                <span *ngFor="let role of user().roles" class="px-2.5 py-0.5 bg-onas-primary/10 text-onas-primary border border-onas-primary/20 rounded-full text-[10px] font-bold uppercase tracking-wider">
                  {{ role }}
                </span>
              </div>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body" *ngIf="!user().roles || user().roles.length === 0">-</span>
            </div>

            <!-- Prop 6: Reference (from missing keys) -->
            <div class="bg-slate-50 dark:bg-onas-ui-hover/30 border border-slate-200 dark:border-onas-border-card rounded-xl p-4 lg:p-5 flex flex-col justify-between gap-1 transition-all duration-200 hover:-translate-y-0.5 hover:shadow-sm">
              <span class="text-[11px] uppercase font-bold text-onas-text-muted tracking-wider">Reference</span>
              <span class="text-sm lg:text-base font-semibold text-onas-text-body">{{ user().reference || '-' }}</span>
            </div>

          </div>
        </div>

        <!-- Section 2: Actions disponibles (Endpoint requirement flags) -->
        <div class="flex flex-col gap-4 pt-2">
          <h3 class="text-[22px] font-black text-onas-text-title uppercase tracking-wider flex items-center gap-2">
            <i class="pi pi-cog text-sm text-onas-primary"></i>
            {{ 'admin.actions_available' | translate }}
          </h3>
          
          <div class="grid grid-cols-1 sm:grid-cols-2 md:grid-cols-4 gap-3">
            <p-button 
              [label]="'admin.edit' | translate" 
              icon="pi pi-pencil" 
              severity="warn" 
              [outlined]="true"
              [routerLink]="['/administrateurs', user().id, 'modifier']"
              styleClass="rounded-xl font-bold text-xs py-3 w-full border border-amber-500/20 hover:bg-amber-500/5">
            </p-button>
            
            <p-button 
              type="button"
              [label]="'admin.reset_pwd' | translate" 
              icon="pi pi-key" 
              severity="info" 
              [outlined]="true"
              [disabled]="resettingPassword() || loading()"
              (click)="resetMdp(); $event.stopPropagation();"
              styleClass="rounded-xl font-bold text-xs py-3 w-full border border-sky-500/20 hover:bg-sky-500/5">
            </p-button>

            <p-button 
              *ngIf="user().status === 'Actif'"
              [label]="'admin.block' | translate" 
              icon="pi pi-ban" 
              severity="danger" 
              [outlined]="true"
              [disabled]="changingStatus() || loading()"
              (onClick)="toggleBlockStatus('0'); $event.stopPropagation();"
              styleClass="rounded-xl font-bold text-xs py-3 w-full border border-red-500/20 hover:bg-red-500/5">
            </p-button>

            <p-button 
              *ngIf="user().status === 'Inactif'"
              [label]="'admin.unblock' | translate" 
              icon="pi pi-check-circle" 
              severity="success" 
              [outlined]="true"
              [disabled]="changingStatus() || loading()"
              (onClick)="toggleBlockStatus('1'); $event.stopPropagation();"
              styleClass="rounded-xl font-bold text-xs py-3 w-full border border-green-500/20 hover:bg-green-500/5">
            </p-button>
            
            <p-button 
              [label]="'admin.disable' | translate" 
              icon="pi pi-trash" 
              severity="danger" 
              [raised]="true"
              (onClick)="deleteAdmin()"
              styleClass="rounded-xl font-bold text-xs py-3 w-full">
            </p-button>
          </div>
        </div>

      </div>

      <!-- Empty State if User Not Found -->
      <div *ngIf="!user() && !loading()" class="bg-onas-bg-card border border-onas-border-card rounded-2xl p-12 shadow-sm text-center">
        <app-empty-state
          [title]="'admin.no_data' | translate"
          [description]="'admin.no_data_desc' | translate"
          icon="pi pi-users">
        </app-empty-state>
      </div>
    </div>
  `
})
export class AdministrateurDetailComponent implements OnInit {
  private readonly adminService = inject(AdministrateurService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly messageService = inject(MessageService);
  private readonly confirmationService = inject(ConfirmationService);
  private readonly translate = inject(TranslateService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly languageService = inject(LanguageService);

  user = signal<any | null>(null);
  loading = signal(false);
  resettingPassword = signal(false);
  changingStatus = signal(false);

  ngOnInit() {
    this.loadUser();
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

  mapAdminToDetailViewModel(admin: any): any {
    const login = admin.login || admin.Login || '-';
    const userName = admin.userName || admin.UserName || admin.login || admin.Login || '-';
    const rolesList = admin.roles || admin.Roles || [];
    const rolesArray = Array.isArray(rolesList) ? rolesList : (typeof rolesList === 'string' ? [rolesList] : []);
    const adminId = admin.idBase || admin.IdBase || admin.login || admin.Login || 'mock-id';

    let initials = 'A';
    if (userName && userName !== '-') {
      initials = userName.split(' ').map((n: string) => n[0]).join('').substring(0, 2).toUpperCase();
    }

    const rawIdObj = admin.id || admin.Id;
    const rawIdStr = this.objectIdToHexString(rawIdObj);

    return {
      id: adminId,
      rawId: rawIdStr,
      initials: initials || 'A',
      name: userName,
      email: login,
      roles: rolesArray,
      status: (admin.statut === '0' || admin.Statut === '0') ? 'Inactif' : 'Actif',
      reference: '-' // real backend object model doesn't have reference, shows -
    };
  }

  loadUser() {
    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.router.navigate(['/administrateurs']);
      return;
    }

    this.loading.set(true);
    this.adminService.listAll().pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false))
    ).subscribe({
      next: (data) => {
        try {
          const list = Array.isArray(data) ? data : [];
          const found = list.find(u => (u.idBase || u.IdBase || u.login || u.Login) === id);
          if (found) {
            this.user.set(this.mapAdminToDetailViewModel(found));
          } else {
            this.user.set(null);
          }
        } catch (err) {
          console.error('Error finding user detail:', err);
          this.user.set(null);
        }
      },
      error: (err) => {
        console.error('Failed to load list of administrators:', err);
        this.user.set(null);
      }
    });
  }

  resetMdp() {
    const targetUser = this.user();
    if (!targetUser || this.resettingPassword()) return;

    this.confirmationService.confirm({
      message: this.translate.instant('admin.confirm_reset_msg'),
      header: this.translate.instant('admin.confirm_reset_title'),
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
        if (this.resettingPassword()) return;
        this.resettingPassword.set(true);
        this.loading.set(true);
        const payload = {
          administrateur: {
            Login: targetUser.email
          },
          utilisateur: null
        };

        this.adminService.reinitialiserPsw(payload).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.loading.set(false);
            this.resettingPassword.set(false);
          })
        ).subscribe({
          next: (res) => {
            if (res && res.password) {
              this.messageService.add({
                severity: 'info',
                summary: 'Nouveau mot de passe',
                detail: `${this.translate.instant('admin.msg_reset_success')}${res.password}`,
                sticky: true
              });
            } else {
              const successMsg = this.translate.instant('admin.reset_mdp_success');
              this.messageService.add({
                severity: 'success',
                summary: this.translate.instant('lbl_success'),
                detail: successMsg,
                life: 5000
              });
            }
          },
          error: (err) => {
            console.error('Failed to reset administrator password:', err);
            const errorMsg = this.translate.instant('admin.reset_mdp_error');
            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: errorMsg,
              life: 5000
            });
          }
        });
      }
    });
  }

  toggleBlockStatus(targetStatus: string) {
    const targetUser = this.user();
    if (!targetUser || this.changingStatus()) return;

    const isBlocking = targetStatus === '0';
    const messageKey = isBlocking ? 'admin.confirm_block_msg_custom' : 'admin.confirm_unblock_msg_custom';
    const headerKey = isBlocking ? 'admin.block' : 'admin.unblock';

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
        if (this.changingStatus()) return;
        this.changingStatus.set(true);
        this.loading.set(true);

        const mongoId = targetUser.rawId;
        const login = targetUser.email;

        const isIdValid = typeof mongoId === 'string' && /^[0-9a-fA-F]{24}$/.test(mongoId);
        const payloadId = isIdValid ? mongoId : login;

        console.log('[AdministrateurDetail] Payload before API call:', {
          id: payloadId,
          login: login,
          statut: targetStatus
        });

        this.adminService.changerStatut(payloadId, login, targetStatus).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            this.loading.set(false);
            this.changingStatus.set(false);
          })
        ).subscribe({
          next: (res) => {
            if (res) {
              const successKey = isBlocking ? 'admin.msg_block_success' : 'admin.msg_unblock_success';
              this.messageService.add({
                severity: 'success',
                summary: this.translate.instant('lbl_success'),
                detail: this.translate.instant(successKey),
                life: 5000
              });
              this.user.update(u => u ? { ...u, status: isBlocking ? 'Inactif' : 'Actif' } : null);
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
            console.error('Failed to change administrator status:', err);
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

  deleteAdmin() {
    const targetUser = this.user();
    if (!targetUser || this.loading()) return;

    const confirmTitle = this.isAr() ? 'حذف حساب المشرف' : 'Supprimer le compte administrateur';
    const confirmMsg = this.isAr() 
      ? 'سيؤدي هذا الإجراء إلى حذف حساب المشرف المحدد نهائيًا. هل تريد الاستمرار؟' 
      : 'Cette action supprimera définitivement le compte administrateur sélectionné. Voulez-vous continuer ?';

    this.confirmationService.confirm({
      message: confirmMsg,
      header: confirmTitle,
      icon: 'pi pi-exclamation-triangle',
      rejectButtonProps: {
        label: this.translate.instant('btn_annuler'),
        severity: 'secondary',
        text: true
      },
      acceptButtonProps: {
        label: this.isAr() ? 'حذف الحساب' : 'Supprimer le compte',
        severity: 'danger'
      },
      accept: () => {
        this.loading.set(true);

        const targetId = targetUser.id;
        const deleteId = targetUser.rawId || targetId;

        this.adminService.delete(deleteId).pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => this.loading.set(false))
        ).subscribe({
          next: () => {
            const successMsg = this.isAr() 
              ? 'تم حذف حساب المشرف بنجاح.' 
              : 'Le compte administrateur a été supprimé avec succès.';
            this.messageService.add({
              severity: 'success',
              summary: this.translate.instant('lbl_success'),
              detail: successMsg,
              life: 5000
            });
            this.router.navigate(['/administrateurs']);
          },
          error: (err) => {
            console.error('Failed to delete administrator:', err);
            let errorMsg = this.isAr() 
              ? 'فشل في حذف حساب المشرف.' 
              : 'Une erreur est survenue lors de la suppression du compte.';
            
            if (err.status === 400 && typeof err.error === 'string') {
              errorMsg = err.error;
            } else if (err.status === 400 && err.error && typeof err.error.message === 'string') {
              errorMsg = err.error.message;
            } else if (err.status === 403) {
              errorMsg = this.isAr() 
                ? 'غير مسموح لك بحذف هذا الحساب.' 
                : 'Action non autorisée.';
            }

            this.messageService.add({
              severity: 'error',
              summary: this.translate.instant('lbl_error'),
              detail: errorMsg,
              life: 5000
            });
          }
        });
      }
    });
  }


  getSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | undefined {
    switch (status) {
      case 'Actif':
        return 'success';
      case 'Inactif':
        return 'danger';
      default:
        return 'info';
    }
  }
}
