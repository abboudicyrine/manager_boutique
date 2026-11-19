export interface StatusConfig {
  labelFr: string;
  labelAr: string;
  severity: 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast';
}

export const BRANCHEMENT_STATUS_CONFIG: { [key: string]: StatusConfig } = {
  '0': {
    labelFr: 'Brouillon',
    labelAr: 'مسودة',
    severity: 'secondary'
  },
  '1': {
    labelFr: 'En attente de pièces jointes',
    labelAr: 'في انتظار المرفقات',
    severity: 'warn'
  },
  '2': {
    labelFr: 'En cours de traitement',
    labelAr: 'في طور المعالجة',
    severity: 'info'
  },
  '3': {
    labelFr: 'Validée',
    labelAr: 'مقبول',
    severity: 'success'
  },
  '4': {
    labelFr: 'Rejetée',
    labelAr: 'مرفوض',
    severity: 'danger'
  },
  '5': {
    labelFr: 'Complément demandé',
    labelAr: 'مستندات إضافية مطلوبة',
    severity: 'contrast'
  },
  '10': {
    labelFr: 'Paiement confirmé',
    labelAr: 'تم تأكيد الدفع',
    severity: 'success'
  }
};

export function getBranchementStatusLabel(etat: string | undefined, isAr: boolean): string {
  if (!etat) return isAr ? 'حالة غير معروفة' : 'État inconnu';
  const config = BRANCHEMENT_STATUS_CONFIG[etat];
  if (config) {
    return isAr ? config.labelAr : config.labelFr;
  }
  return isAr ? 'حالة غير معروفة' : 'État inconnu';
}

export function getBranchementStatusSeverity(etat: string | undefined): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast' {
  if (!etat) return 'secondary';
  const config = BRANCHEMENT_STATUS_CONFIG[etat];
  return config ? config.severity : 'secondary';
}

export function getDocumentStatusLabel(status: string | undefined, isAr: boolean): string {
  if (!status) return isAr ? 'الملف الورقي كامل' : 'Documents complets';
  switch (status) {
    case 'INITIAL_DOCUMENTS_PENDING':
      return isAr ? 'وثائق أولية ناقصة' : 'Documents initiaux manquants';
    case 'INITIAL_DOCUMENTS_COMPLETE':
      return isAr ? 'وثائق أولية كاملة' : 'Documents initiaux complets';
    case 'COMPLEMENT_REQUESTED':
      return isAr ? 'وثائق إضافية مطلوبة' : 'Complément demandé';
    case 'COMPLEMENT_SUBMITTED':
      return isAr ? 'تم إرسال الوثائق الإضافية' : 'Complément transmis';
    case 'AFTER_SURVEY_DOCUMENTS_PENDING':
      return isAr ? 'ترخيص الطرقات ناقص' : 'Autorisation de voirie manquante';
    case 'DOCUMENTS_COMPLETE':
      return isAr ? 'الملف الورقي كامل' : 'Documents complets';
    default:
      return status;
  }
}

export function getDocumentStatusSeverity(status: string | undefined): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast' {
  if (!status) return 'success';
  switch (status) {
    case 'INITIAL_DOCUMENTS_PENDING':
    case 'AFTER_SURVEY_DOCUMENTS_PENDING':
      return 'warn';
    case 'COMPLEMENT_REQUESTED':
      return 'danger';
    case 'COMPLEMENT_SUBMITTED':
      return 'info';
    case 'INITIAL_DOCUMENTS_COMPLETE':
    case 'DOCUMENTS_COMPLETE':
      return 'success';
    default:
      return 'secondary';
  }
}

export function getPaymentStatusLabel(status: string | undefined, isAr: boolean): string {
  if (!status) return isAr ? 'غير مطلوب' : 'Non requis';
  switch (status) {
    case 'NOT_REQUIRED':
      return isAr ? 'غير مطلوب' : 'Non requis';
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
      return status;
  }
}

export function getPaymentStatusSeverity(status: string | undefined): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast' {
  if (!status) return 'secondary';
  switch (status) {
    case 'NOT_REQUIRED':
    case 'CANCELLED':
      return 'secondary';
    case 'WAITING_FOR_QUOTE':
    case 'PROCESSING':
    case 'PENDING':
    case 'INITIATED':
    case 'AWAITING_PROOF_VALIDATION':
      return 'warn';
    case 'QUOTE_READY':
    case 'AVAILABLE':
      return 'info';
    case 'PAID':
      return 'success';
    case 'FAILED':
    case 'EXPIRED':
      return 'danger';
    default:
      return 'secondary';
  }
}
