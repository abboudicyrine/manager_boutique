import { Component, OnInit, inject, signal, DestroyRef, computed } from '@angular/core';
import { CommonModule, DecimalPipe, DatePipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { TranslateModule, TranslateService } from '@ngx-translate/core';
import { TableModule } from 'primeng/table';
import { TagModule } from 'primeng/tag';
import { ButtonModule } from 'primeng/button';
import { InputTextModule } from 'primeng/inputtext';
import { TooltipModule } from 'primeng/tooltip';
import { DialogModule } from 'primeng/dialog';
import { SelectModule } from 'primeng/select';
import { DatePickerModule } from 'primeng/datepicker';
import { MessageService } from 'primeng/api';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs/operators';
import { PageHeaderComponent } from '../../shared/components/page-header.component';
import { EmptyStateComponent } from '../../shared/components/empty-state.component';
import { PaiementService } from '../../core/services/paiement.service';
import { AuthStore } from '../../core/auth/auth.store';
import { LanguageService } from '../../core/services/language.service';
import { formatDateForApi } from '../../core/utils/date.utils';
import {
  AdminPaymentSearchCriteria,
  AdminPaymentSummary,
  AdminPaymentDetail
} from '../../core/models/admin-payment.model';

@Component({
  selector: 'app-paiements',
  standalone: true,
  imports: [
    CommonModule,
    FormsModule,
    TranslateModule,
    TableModule,
    TagModule,
    ButtonModule,
    InputTextModule,
    TooltipModule,
    DialogModule,
    SelectModule,
    DatePickerModule,
    PageHeaderComponent,
    EmptyStateComponent,
    DecimalPipe,
    DatePipe
  ],
  templateUrl: './paiements.component.html',
  styles: [`
    /* Premium absolute input wrapper */
    .onas-search-input-wrapper {
      position: relative !important;
      width: 100% !important;
      display: flex !important;
      align-items: center !important;
    }
    
    /* Centralized absolute icon */
    .onas-search-input-wrapper i {
      position: absolute !important;
      top: 50% !important;
      transform: translateY(-50%) !important;
      font-size: 0.875rem !important;
      color: var(--onas-text-muted) !important;
      pointer-events: none !important;
      z-index: 10 !important;
      width: 16px !important;
      height: 16px !important;
      display: flex !important;
      align-items: center !important;
      justify-content: center !important;
    }
    
    /* Custom Input styling to prevent PrimeNG directive overrides */
    .onas-search-input {
      width: 100% !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
      transition: all 0.3s ease-in-out !important;
      outline: none !important;
      height: 42px !important;
    }
    
    /* LTR Logic: Left icon, left padding */
    :host-context([dir="ltr"]) .onas-search-input-wrapper i,
    :host:not([dir="rtl"]) .onas-search-input-wrapper i {
      left: 16px !important;
      right: auto !important;
    }
    
    :host-context([dir="ltr"]) .onas-search-input,
    :host:not([dir="rtl"]) .onas-search-input {
      padding-left: 48px !important;
      padding-right: 16px !important;
    }
    
    /* RTL Logic: Right icon, right padding */
    :host-context([dir="rtl"]) .onas-search-input-wrapper i {
      right: 16px !important;
      left: auto !important;
    }
    
    :host-context([dir="rtl"]) .onas-search-input {
      padding-right: 48px !important;
      padding-left: 16px !important;
    }
    
    .onas-search-input:hover {
      border-color: rgba(148, 163, 184, 0.5) !important;
    }
    
    .onas-search-input:focus {
      border-color: var(--onas-ui-text-accent) !important;
      box-shadow: 0 0 0 2px rgba(59, 130, 246, 0.1) !important;
    }

    /* Datepicker alignment & styling harmony */
    ::ng-deep .p-datepicker {
      width: 100% !important;
    }
    ::ng-deep .p-datepicker input,
    ::ng-deep .p-datepicker-input {
      width: 100% !important;
      height: 42px !important;
      font-size: 0.75rem !important;
      font-weight: 600 !important;
      border-radius: 0.75rem !important;
      border: 1px solid var(--onas-border-card) !important;
      background: var(--onas-bg-card) !important;
      color: var(--onas-text-body) !important;
    }
    
    :host-context([dir="ltr"]) ::ng-deep .p-datepicker input,
    :host:not([dir="rtl"]) ::ng-deep .p-datepicker input,
    :host-context([dir="ltr"]) ::ng-deep .p-datepicker-input,
    :host:not([dir="rtl"]) ::ng-deep .p-datepicker-input {
      padding-left: 1rem !important;
      padding-right: 2.5rem !important;
    }
    
    :host-context([dir="rtl"]) ::ng-deep .p-datepicker input,
    :host-context([dir="rtl"]) ::ng-deep .p-datepicker-input {
      padding-right: 1rem !important;
      padding-left: 2.5rem !important;
    }
  `]
})
export class PaiementsComponent implements OnInit {
  private readonly paiementService = inject(PaiementService);
  private readonly authStore = inject(AuthStore);
  private readonly messageService = inject(MessageService);
  private readonly translateService = inject(TranslateService);
  private readonly languageService = inject(LanguageService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly sanitizer = inject(DomSanitizer);

  readonly isAr = computed(() => this.languageService.currentLang() === 'ar');

  // Proof Preview Modal state
  readonly previewLoading = signal<boolean>(false);
  previewVisible = false;
  previewSafeUrl: SafeResourceUrl | null = null;
  private previewObjectUrl: string | null = null;
  previewMimeType = '';
  previewFileName = '';
  private currentPreviewPaymentId: string | null = null;
  currentPreviewType: 'proof' | 'commitment' = 'proof';

  constructor() {
    this.destroyRef.onDestroy(() => this.clearPreviewResources());
  }

  // ==========================================
  // BRANCHEMENT DEVIS PAYMENTS STATE
  // ==========================================
  readonly branchementPayments = signal<AdminPaymentSummary[]>([]);
  readonly totalBranchementRecords = signal<number>(0);
  readonly loadingBranchement = signal<boolean>(false);

  // Filter criteria for branchement payments
  filterRefDemande = '';
  filterDateFrom: Date | null = null;
  filterDateTo: Date | null = null;
  filterPaymentMethod = '';
  filterStatus = '';
  filterTraitement = ''; // '', 'a_traiter', 'traite'
  branchementPage = 1;
  branchementPageSize = 10;

  // Filter dropdown options
  readonly modeOptions = [
    { labelKey: 'admin_paiements.filters.all_modes', value: '' },
    { labelKey: 'admin_paiements.filters.mode_web', value: 'WebClickToPay' },
    { labelKey: 'admin_paiements.filters.mode_ccp', value: 'CcpTransfer' },
    { labelKey: 'admin_paiements.filters.mode_bank', value: 'BankTransfer' },
    { labelKey: 'admin_paiements.filters.mode_facility', value: 'Facility' },
  ];

  readonly statusOptions = [
    { labelKey: 'admin_paiements.filters.all_statuses', value: '' },
    { labelKey: 'admin_paiements.statuses.Succeeded', value: 'Succeeded' },
    { labelKey: 'admin_paiements.statuses.AwaitingProofValidation', value: 'AwaitingProofValidation' },
    { labelKey: 'admin_paiements.statuses.AwaitingCommitment', value: 'AwaitingCommitment' },
    { labelKey: 'admin_paiements.statuses.AwaitingFirstInstallment', value: 'AwaitingFirstInstallment' },
    { labelKey: 'admin_paiements.statuses.Redirected', value: 'Redirected' },
    { labelKey: 'admin_paiements.statuses.Failed', value: 'Failed' },
    { labelKey: 'admin_paiements.statuses.Expired', value: 'Expired' },
  ];

  readonly traitementOptions = [
    { labelKey: 'admin_paiements.filters.all_traitements', value: '' },
    { labelKey: 'admin_paiements.filters.a_traiter', value: 'a_traiter' },
    { labelKey: 'admin_paiements.filters.traite', value: 'traite' },
  ];

  // Details Modal state
  readonly showDetailModal = signal<boolean>(false);
  readonly selectedPayment = signal<AdminPaymentDetail | null>(null);
  readonly loadingDetail = signal<boolean>(false);
  readonly downloadingDoc = signal<boolean>(false);

  // Mark-processed Confirmation Modal state
  readonly showProcessModal = signal<boolean>(false);
  readonly paymentToProcess = signal<AdminPaymentSummary | AdminPaymentDetail | null>(null);
  processingNotes = '';
  readonly processingAction = signal<boolean>(false);

  ngOnInit() {
    this.searchBranchement(1);
  }

  // ==========================================
  // BRANCHEMENT DEVIS METHODS
  // ==========================================
  searchBranchement(page: number = 1) {
    this.branchementPage = page;
    this.loadingBranchement.set(true);

    let isProcessed: boolean | undefined = undefined;
    if (this.filterTraitement === 'traite') isProcessed = true;
    else if (this.filterTraitement === 'a_traiter') isProcessed = false;

    const criteria: AdminPaymentSearchCriteria = {
      referenceDemande: this.filterRefDemande ? this.filterRefDemande.trim() : undefined,
      dateFrom: formatDateForApi(this.filterDateFrom),
      dateTo: formatDateForApi(this.filterDateTo),
      paymentMethod: this.filterPaymentMethod ? this.filterPaymentMethod : undefined,
      status: this.filterStatus ? this.filterStatus : undefined,
      isProcessedByAdmin: isProcessed,
      page: this.branchementPage,
      pageSize: this.branchementPageSize
    };

    this.paiementService.searchBranchementPayments(criteria).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loadingBranchement.set(false))
    ).subscribe({
      next: (res) => {
        this.branchementPayments.set(res.items || []);
        this.totalBranchementRecords.set(res.totalCount || 0);
      },
      error: (err) => {
        console.error('Failed to search branchement payments:', err);
        this.branchementPayments.set([]);
        this.totalBranchementRecords.set(0);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_loading')
        });
      }
    });
  }

  resetBranchementFilters() {
    this.filterRefDemande = '';
    this.filterDateFrom = null;
    this.filterDateTo = null;
    this.filterPaymentMethod = '';
    this.filterStatus = '';
    this.filterTraitement = '';
    this.searchBranchement(1);
  }

  onBranchementPageChange(event: any) {
    const pageIndex = Math.floor(event.first / event.rows) + 1;
    this.branchementPageSize = event.rows;
    this.searchBranchement(pageIndex);
  }

  openPaymentDetail(id: string) {
    this.loadingDetail.set(true);
    this.selectedPayment.set(null);
    this.showDetailModal.set(true);

    this.paiementService.getBranchementPaymentDetail(id).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loadingDetail.set(false))
    ).subscribe({
      next: (detail) => {
        this.selectedPayment.set(detail);
      },
      error: (err) => {
        console.error('Failed to get payment detail:', err);
        this.showDetailModal.set(false);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_loading')
        });
      }
    });
  }

  closeDetailModal() {
    this.closePreview();
    this.showDetailModal.set(false);
    this.selectedPayment.set(null);
  }

  previewProof(id: string, fileName?: string) {
    this.clearPreviewResources();
    this.currentPreviewPaymentId = id;
    this.currentPreviewType = 'proof';
    this.previewLoading.set(true);
    this.previewVisible = true;
    this.previewFileName = fileName || `Justificatif_Paiement_${id}`;

    this.paiementService.getBranchementPaymentProof(id, false).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.previewLoading.set(false))
    ).subscribe({
      next: (blob) => {
        this.previewMimeType = blob.type || this.guessMimeType(fileName) || 'application/octet-stream';
        this.previewObjectUrl = URL.createObjectURL(blob);
        this.previewSafeUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.previewObjectUrl);
      },
      error: (err) => {
        console.error('Failed to preview proof:', err);
        this.closePreview();
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ' : 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_preview') ||
                  (this.isAr() ? 'تعذر فتح المستند.' : 'Impossible d\'ouvrir le document.')
        });
      }
    });
  }

  previewCommitment(id: string, fileName?: string) {
    this.clearPreviewResources();
    this.currentPreviewPaymentId = id;
    this.currentPreviewType = 'commitment';
    this.previewLoading.set(true);
    this.previewVisible = true;
    this.previewFileName = fileName || `Engagement_Facilite_${id}.pdf`;

    this.paiementService.getBranchementPaymentCommitment(id, false).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.previewLoading.set(false))
    ).subscribe({
      next: (blob) => {
        this.previewMimeType = blob.type || this.guessMimeType(fileName) || 'application/pdf';
        this.previewObjectUrl = URL.createObjectURL(blob);
        this.previewSafeUrl = this.sanitizer.bypassSecurityTrustResourceUrl(this.previewObjectUrl);
      },
      error: (err) => {
        console.error('Failed to preview commitment:', err);
        this.closePreview();
        this.messageService.add({
          severity: 'error',
          summary: this.isAr() ? 'خطأ' : 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_preview') ||
                  (this.isAr() ? 'تعذر فتح المستند.' : 'Impossible d\'ouvrir le document.')
        });
      }
    });
  }

  downloadCurrentPreview() {
    if (this.currentPreviewPaymentId) {
      if (this.currentPreviewType === 'commitment') {
        this.downloadCommitment(this.currentPreviewPaymentId, this.previewFileName);
      } else {
        this.downloadProof(this.currentPreviewPaymentId, this.previewFileName);
      }
    }
  }

  isPdfPreview(): boolean {
    return this.previewMimeType === 'application/pdf' || this.previewFileName.toLowerCase().endsWith('.pdf');
  }

  isImagePreview(): boolean {
    return this.previewMimeType.startsWith('image/') ||
           /\.(png|jpe?g|webp|gif)$/i.test(this.previewFileName);
  }

  closePreview() {
    this.previewVisible = false;
    this.clearPreviewResources();
  }

  private clearPreviewResources(): void {
    if (this.previewObjectUrl) {
      URL.revokeObjectURL(this.previewObjectUrl);
    }
    this.previewObjectUrl = null;
    this.previewSafeUrl = null;
    this.previewFileName = '';
    this.previewMimeType = '';
    this.currentPreviewPaymentId = null;
  }

  private guessMimeType(fileName?: string): string {
    if (!fileName) return '';
    const lower = fileName.toLowerCase();
    if (lower.endsWith('.pdf')) return 'application/pdf';
    if (lower.endsWith('.png')) return 'image/png';
    if (lower.endsWith('.jpg') || lower.endsWith('.jpeg')) return 'image/jpeg';
    return '';
  }

  downloadWebSlip(id: string) {
    this.downloadingDoc.set(true);
    this.paiementService.getBranchementWebDocument(id, true).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.downloadingDoc.set(false))
    ).subscribe({
      next: (blob) => {
        this.saveBlob(blob, `Fiche_Paiement_ONAS_${id}.pdf`);
      },
      error: (err) => {
        console.error('Failed to download payment slip:', err);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_download')
        });
      }
    });
  }

  downloadProof(id: string, originalName?: string) {
    this.downloadingDoc.set(true);
    this.paiementService.getBranchementPaymentProof(id, true).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.downloadingDoc.set(false))
    ).subscribe({
      next: (blob) => {
        const safeName = originalName || `Justificatif_Paiement_${id}.pdf`;
        this.saveBlob(blob, safeName);
      },
      error: (err) => {
        console.error('Failed to download proof:', err);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_download')
        });
      }
    });
  }

  downloadCommitment(id: string, originalName?: string) {
    this.downloadingDoc.set(true);
    this.paiementService.getBranchementPaymentCommitment(id, true).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.downloadingDoc.set(false))
    ).subscribe({
      next: (blob) => {
        const safeName = originalName || `Engagement_Facilite_${id}.pdf`;
        this.saveBlob(blob, safeName);
      },
      error: (err) => {
        console.error('Failed to download commitment:', err);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_download')
        });
      }
    });
  }

  openProcessModal(payment: AdminPaymentSummary | AdminPaymentDetail) {
    this.paymentToProcess.set(payment);
    this.processingNotes = '';
    this.showProcessModal.set(true);
  }

  closeProcessModal() {
    this.showProcessModal.set(false);
    this.paymentToProcess.set(null);
    this.processingNotes = '';
  }

  confirmProcess() {
    const payment = this.paymentToProcess();
    if (!payment) return;

    this.processingAction.set(true);
    this.paiementService.markPaymentProcessed(payment.id, { notes: this.processingNotes }).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.processingAction.set(false))
    ).subscribe({
      next: (res) => {
        this.closeProcessModal();
        this.messageService.add({
          severity: 'success',
          summary: 'Succès',
          detail: res.alreadyProcessed
            ? this.translateService.instant('admin_paiements.messages.already_marked')
            : this.translateService.instant('admin_paiements.messages.success_marked')
        });
        // Reload list and details if open
        this.searchBranchement(this.branchementPage);
        if (this.selectedPayment() && this.selectedPayment()?.id === payment.id) {
          this.openPaymentDetail(payment.id);
        }
      },
      error: (err) => {
        console.error('Failed to mark payment processed:', err);
        this.messageService.add({
          severity: 'error',
          summary: 'Erreur',
          detail: this.translateService.instant('admin_paiements.messages.error_marking')
        });
      }
    });
  }

  canMarkProcessed(payment: AdminPaymentSummary | AdminPaymentDetail | null): boolean {
    if (!payment || payment.isProcessedByAdmin) return false;
    if (payment.paymentMethod === 'CcpTransfer' || payment.paymentMethod === 'BankTransfer') {
      return payment.status === 'Succeeded' && !!payment.hasProofDocument;
    }
    return payment.status === 'Succeeded';
  }

  getBranchementStatusSeverity(status: string): 'success' | 'warn' | 'danger' | 'info' | 'secondary' {
    switch (status) {
      case 'Succeeded':
        return 'success';
      case 'AwaitingProofValidation':
      case 'AwaitingFirstInstallment':
        return 'warn';
      case 'AwaitingCommitment':
      case 'Redirected':
        return 'info';
      case 'Draft':
      case 'Pending':
        return 'secondary';
      case 'Failed':
      case 'Rejected':
      case 'Expired':
      case 'Cancelled':
        return 'danger';
      default:
        return 'secondary';
    }
  }

  getPaymentMethodIcon(method: string): string {
    switch (method) {
      case 'WebClickToPay':
        return 'pi pi-credit-card';
      case 'CcpTransfer':
        return 'pi pi-envelope';
      case 'BankTransfer':
        return 'pi pi-building';
      case 'Facility':
        return 'pi pi-calculator';
      default:
        return 'pi pi-wallet';
    }
  }

  getShortPaymentMethodLabel(method: string): string {
    switch (method) {
      case 'WebClickToPay':
        return this.translateService.instant('admin_paiements.filters.mode_web');
      case 'CcpTransfer':
        return this.translateService.instant('admin_paiements.filters.mode_ccp');
      case 'BankTransfer':
        return this.translateService.instant('admin_paiements.filters.mode_bank');
      case 'Facility':
        return this.translateService.instant('admin_paiements.filters.mode_facility');
      default:
        return method;
    }
  }

  private saveBlob(blob: Blob, filename: string) {
    const url = window.URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = filename;
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    window.URL.revokeObjectURL(url);
  }
}
