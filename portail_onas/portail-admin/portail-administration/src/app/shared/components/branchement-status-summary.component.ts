import { Component, input, computed, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TagModule } from 'primeng/tag';
import { TooltipModule } from 'primeng/tooltip';
import { TranslateService } from '@ngx-translate/core';

@Component({
  selector: 'app-branchement-status-summary',
  standalone: true,
  imports: [CommonModule, TagModule, TooltipModule],
  template: `
    <div class="flex flex-col gap-1.5" [ngClass]="styleClass()" [dir]="isAr() ? 'rtl' : 'ltr'">
      <!-- NIVEAU 1 : ÉTAT GLOBAL -->
      <div *ngIf="etat()" class="flex items-center animate-fadein">
        <p-tag 
          [value]="globalLabel()" 
          [severity]="globalSeverity()" 
          [rounded]="rounded()"
          [icon]="globalIcon()"
          [ariaLabel]="isAr() ? 'حالة الطلب: ' + globalLabel() : 'Statut global de la demande: ' + globalLabel()"
          [styleClass]="'px-3 py-1 font-bold text-xs uppercase tracking-widest shadow-sm ' + badgeClass()">
        </p-tag>
      </div>

      <!-- NIVEAU 2 : MÉTADONNÉES (Admin variant only) -->
      <div *ngIf="variant() === 'admin' && (dateCreation() || libelleArrondissement())" 
           class="flex flex-wrap items-center gap-x-3 gap-y-1 text-xs font-semibold text-onas-text-muted mt-0.5">
        <span *ngIf="dateCreation()" class="flex items-center gap-1">
          <i class="pi pi-calendar opacity-75"></i>
          <span>{{ isAr() ? 'تاريخ الإيداع' : 'Déposée le' }} : <span dir="ltr" class="inline-block">{{ dateCreation() }}</span></span>
        </span>
        <span *ngIf="dateCreation() && libelleArrondissement()" class="text-slate-300 dark:text-zinc-700 hidden sm:inline">|</span>
        <span *ngIf="libelleArrondissement()" class="flex items-center gap-1">
          <i class="pi pi-map-marker opacity-75"></i>
          <span>{{ isAr() ? 'الدائرة المسؤولة' : 'Arrondissement responsable' }} : <bdi>{{ libelleArrondissement() }}</bdi></span>
        </span>
      </div>

      <!-- NIVEAU 3 : INDICATEURS SECONDAIRES -->
      <!-- Document secondary status line -->
      <div *ngIf="docText()" 
           class="flex items-center gap-1.5 mt-0.5 text-xs font-bold transition-all duration-300 animate-fadein">
        <i [class]="docIcon() + ' ' + docColorClass() + ' text-sm'"></i>
        <span [class]="docColorClass() + ' opacity-90 dark:opacity-80'">{{ docText() }}</span>
      </div>

      <!-- Payment secondary status line -->
      <div *ngIf="shouldDisplayPayment()" 
           class="flex items-center gap-1.5 mt-0.5 text-xs font-bold transition-all duration-300 animate-fadein">
        <i [class]="payIcon() + ' ' + payColorClass() + ' text-sm'"></i>
        <span [class]="payColorClass() + ' opacity-90 dark:opacity-80'">{{ payText() }}</span>
      </div>
    </div>
  `
})
export class BranchementStatusSummaryComponent {
  private readonly translate = inject(TranslateService);

  etat = input<string | undefined>();
  statutPaiement = input<string | null | undefined>();
  statutDocuments = input<string | null | undefined>();
  statutVoirie = input<string | null | undefined>();
  documents = input<any[] | undefined>();
  dateCreation = input<string | undefined>();
  libelleArrondissement = input<string | undefined>();
  variant = input<'citizen' | 'admin'>('citizen');
  styleClass = input<string>('items-start sm:items-end text-start sm:text-end');
  rounded = input<boolean>(true);

  isAr(): boolean {
    return this.translate.currentLang === 'ar';
  }

  globalLabel = computed(() => {
    const code = this.etat();
    const isAr = this.isAr();
    switch (code) {
      case '0':
        return isAr ? 'مسودة' : 'Brouillon';
      case '1':
        return isAr ? 'في انتظار المرفقات' : 'En attente de pièces jointes';
      case '2':
        return isAr ? 'قيد المعالجة' : 'En cours de traitement';
      case '3':
        return isAr ? 'مقبول' : 'Validée';
      case '4':
        return isAr ? 'مرفوض' : 'Rejetée';
      case '5':
        return isAr ? 'مستندات إضافية مطلوبة' : 'Complément demandé';
      case '10':
        return isAr ? 'تم تأكيد الدفع' : 'Paiement confirmé';
      default:
        return isAr ? 'حالة غير معروفة' : 'État inconnu';
    }
  });

  globalSeverity = computed(() => {
    const code = this.etat();
    switch (code) {
      case '0':
        return 'secondary';
      case '1':
        return 'warn';
      case '2':
        return 'info';
      case '3':
        return 'success';
      case '4':
        return 'danger';
      case '5':
        return 'contrast';
      case '10':
        return 'success';
      default:
        return 'secondary';
    }
  });

  globalIcon = computed(() => {
    const code = this.etat();
    switch (code) {
      case '0': return 'pi pi-pencil';
      case '1': return 'pi pi-file';
      case '2': return '';
      case '3': return 'pi pi-check';
      case '4': return 'pi pi-times';
      case '5': return 'pi pi-exclamation-circle';
      case '10': return 'pi pi-check-circle';
      default: return 'pi pi-info-circle';
    }
  });

  badgeClass = computed(() => {
    const code = this.etat();
    if (code === '5') {
      return 'bg-zinc-800 text-white dark:bg-zinc-100 dark:text-zinc-950 border border-zinc-700';
    }
    return '';
  });

  isTerminalState(etat: string | null | undefined): boolean {
    return ['4', 'REJECTED', 'COMPLETED', 'CLOSED', 'CANCELLED']
      .includes((etat ?? '').trim().toUpperCase());
  }

  private resolveDocumentStatus(): string | null {
    let status = this.statutDocuments();
    const vStatus = (this.statutVoirie() || '').toUpperCase();
    const isVoirieRequired = vStatus === 'REQUISE' || vStatus === 'REFUSEE';

    // If status came as AFTER_SURVEY_DOCUMENTS_PENDING from stale data,
    // but Voirie is NOT required (null, NON_REQUISE, SOUMISE, VALIDEE), re-evaluate!
    if (status === 'AFTER_SURVEY_DOCUMENTS_PENDING' && !isVoirieRequired) {
      status = null;
    }

    if (status && status.trim() !== '') {
      return status;
    }

    const docs = this.documents() || [];
    if (!docs || docs.length === 0) {
      return null;
    }

    const activeComplement = this.etat() === '5';
    const activeAfterSurvey = isVoirieRequired;
    const activeAfterPayment = this.statutPaiement() === 'PAID';

    const applicableDocs = docs.filter(d => {
      if (!(d.required === true || d.isRequired === true)) {
        return false;
      }
      const code = (d.code || '').toUpperCase();
      if (code === 'DEMANDE_VOIRIE') {
        return isVoirieRequired;
      }
      const stage = (d.stage || '').toUpperCase();
      switch (stage) {
        case 'INITIAL':
        case '':
          return true;
        case 'COMPLEMENT':
          return activeComplement;
        case 'AFTER_SURVEY':
          return activeAfterSurvey;
        case 'AFTER_PAYMENT':
          return activeAfterPayment;
        default:
          return false;
      }
    });

    const hasMissing = applicableDocs.some(d => !(d.uploaded === true || d.isUploaded === true));
    if (hasMissing) {
      if (activeComplement) {
        return 'COMPLEMENT_REQUESTED';
      }
      if (activeAfterSurvey && applicableDocs.some(d => d.stage === 'AFTER_SURVEY' && !(d.uploaded === true || d.isUploaded === true))) {
        return 'AFTER_SURVEY_DOCUMENTS_PENDING';
      }
      if (activeAfterPayment && applicableDocs.some(d => d.stage === 'AFTER_PAYMENT' && !(d.uploaded === true || d.isUploaded === true))) {
        return 'AFTER_PAYMENT_PENDING';
      }
      return 'INITIAL_DOCUMENTS_PENDING';
    }

    return 'DOCUMENTS_COMPLETE';
  }

  docText = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return null;
    }
    const resolvedStatus = this.resolveDocumentStatus();
    if (!resolvedStatus) return null;
    const isAr = this.isAr();

    if (resolvedStatus === 'INITIAL_DOCUMENTS_PENDING') {
      const docs = this.documents() || [];
      const missingCount = docs.filter(d => 
        (d.required === true || d.isRequired === true) && 
        !(d.uploaded === true || d.isUploaded === true) &&
        (!d.stage || d.stage === 'INITIAL')
      ).length;

      if (missingCount > 0) {
        return isAr 
          ? `بقيت ${missingCount} وثائق يتعين تقديمها` 
          : `${missingCount} pièces restent à fournir`;
      }
      return isAr ? 'وثائق مرفقة ناقصة' : 'Pièces jointes manquantes';
    }

    switch (resolvedStatus) {
      case 'INITIAL_DOCUMENTS_PENDING':
      case 'DOCUMENTS_PENDING':
      case 'AFTER_SURVEY_DOCUMENTS_PENDING':
        return isAr ? 'وثائق مرفقة ناقصة' : 'Pièces jointes manquantes';
      case 'COMPLEMENT_REQUESTED':
        return isAr ? 'مستندات إضافية مطلوبة' : 'Documents complémentaires demandés';
      case 'COMPLEMENT_SUBMITTED':
      case 'UNDER_REVIEW':
        return isAr ? 'وثائق قيد التحقق' : 'Documents en cours de vérification';
      case 'DOCUMENTS_COMPLETE':
      case 'COMPLETE':
      case 'INITIAL_DOCUMENTS_COMPLETE':
        return isAr ? 'ملف الوثائق كامل' : 'Dossier documentaire complet';
      default:
        return null;
    }
  });

  docIcon = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return '';
    }
    const resolvedStatus = this.resolveDocumentStatus();
    if (!resolvedStatus) return '';

    switch (resolvedStatus) {
      case 'INITIAL_DOCUMENTS_PENDING':
      case 'DOCUMENTS_PENDING':
      case 'AFTER_SURVEY_DOCUMENTS_PENDING':
        return 'pi pi-exclamation-triangle';
      case 'COMPLEMENT_REQUESTED':
        return 'pi pi-question-circle';
      case 'COMPLEMENT_SUBMITTED':
      case 'UNDER_REVIEW':
        return 'pi pi-sync pi-spin';
      case 'DOCUMENTS_COMPLETE':
      case 'COMPLETE':
      case 'INITIAL_DOCUMENTS_COMPLETE':
        return 'pi pi-check-circle';
      default:
        return '';
    }
  });

  docColorClass = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return '';
    }
    const resolvedStatus = this.resolveDocumentStatus();
    if (!resolvedStatus) return '';

    switch (resolvedStatus) {
      case 'INITIAL_DOCUMENTS_PENDING':
      case 'DOCUMENTS_PENDING':
      case 'AFTER_SURVEY_DOCUMENTS_PENDING':
        return 'text-amber-600 dark:text-amber-400';
      case 'COMPLEMENT_REQUESTED':
        return 'text-red-500 dark:text-red-400';
      case 'COMPLEMENT_SUBMITTED':
      case 'UNDER_REVIEW':
        return 'text-blue-500 dark:text-blue-400';
      case 'DOCUMENTS_COMPLETE':
      case 'COMPLETE':
      case 'INITIAL_DOCUMENTS_COMPLETE':
        return 'text-emerald-600 dark:text-emerald-400';
      default:
        return 'text-slate-500';
    }
  });

  shouldDisplayPayment = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return false;
    }
    const status = this.statutPaiement();
    return status && status.trim() !== '';
  });

  payText = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return null;
    }
    const status = this.statutPaiement();
    const isAr = this.isAr();
    if (!status) return null;
    switch (status) {
      case 'NOT_REQUIRED':
        return isAr ? 'الدفع غير مطلوب' : 'Paiement non requis';
      case 'WAITING_FOR_QUOTE':
        return isAr ? 'في انتظار عرض السعر' : 'En attente de devis';
      case 'QUOTE_READY':
      case 'AVAILABLE':
        return isAr ? 'عرض السعر جاهز' : 'Devis disponible';
      case 'PROCESSING':
      case 'PENDING':
      case 'INITIATED':
        return isAr ? 'الدفع قيد المعالجة' : 'Paiement en cours';
      case 'AWAITING_PROOF_VALIDATION':
        return isAr ? 'في انتظار التحقق من الإثبات' : 'Justificatif en attente';
      case 'PAID':
        return isAr ? 'خالص / مدفوع' : 'Payé';
      case 'FAILED':
        return isAr ? 'فشل عملية الدفع' : 'Paiement échoué';
      case 'CANCELLED':
        return isAr ? 'ملغى' : 'Annulé';
      case 'EXPIRED':
        return isAr ? 'منتهي الصلاحية' : 'Expiré';
      default:
        return null;
    }
  });

  payIcon = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return '';
    }
    const status = this.statutPaiement();
    if (!status) return '';
    switch (status) {
      case 'PAID': return 'pi pi-check-circle';
      case 'FAILED':
      case 'EXPIRED':
        return 'pi pi-times-circle';
      case 'PROCESSING':
      case 'PENDING':
      case 'INITIATED':
      case 'AWAITING_PROOF_VALIDATION':
        return 'pi pi-spin pi-spinner';
      default: return 'pi pi-credit-card';
    }
  });

  payColorClass = computed(() => {
    if (this.isTerminalState(this.etat())) {
      return '';
    }
    const status = this.statutPaiement();
    if (!status) return '';
    switch (status) {
      case 'PAID': return 'text-emerald-600 dark:text-emerald-400';
      case 'FAILED':
      case 'EXPIRED':
      case 'CANCELLED':
        return 'text-red-500 dark:text-red-400';
      case 'PROCESSING':
      case 'PENDING':
      case 'INITIATED':
      case 'AWAITING_PROOF_VALIDATION':
        return 'text-amber-600 dark:text-amber-400';
      default: return 'text-sky-500 dark:text-sky-400';
    }
  });
}
