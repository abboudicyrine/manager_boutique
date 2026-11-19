export function getBranchementStatusLabelKey(statut: string | undefined): string {
  if (!statut) return 'gestion_branchements.status.inconnu';
  const val = statut.toLowerCase().trim();
  if (val === '0' || val.includes('brouillon') || val.includes('مسودة')) return 'gestion_branchements.status.brouillon';
  if (val === '1' || val.includes('pièces') || val.includes('المرفقات') || val.includes('attente de')) return 'gestion_branchements.status.attente_pj';
  if (val === '2' || val.includes('en cours') || val.includes('traitement') || val.includes('instruction') || val.includes('دراسة')) return 'gestion_branchements.status.en_cours';
  if (val === '3' || val.includes('valid') || val.includes('مقبول') || val.includes('approuv')) return 'gestion_branchements.status.validee';
  if (val === '4' || val.includes('rejet') || val.includes('مرفوض') || val.includes('refus')) return 'gestion_branchements.status.rejetee';
  if (val === '5' || val.includes('complément') || val.includes('استكمال') || val.includes('تكميل')) return 'gestion_branchements.status.attente_complement';
  if (val === '10' || val.includes('paiement') || val.includes('دفّع') || val.includes('الدفع')) return 'gestion_branchements.status.paiement_confirme';
  return 'gestion_branchements.status.inconnu';
}

export function getBranchementStatusSeverity(statut: string | undefined): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast' {
  if (!statut) return 'secondary';
  const val = statut.toLowerCase().trim();
  if (val === '0' || val.includes('brouillon') || val.includes('مسودة')) return 'secondary';
  if (val === '1' || val.includes('pièces') || val.includes('المرفقات') || val.includes('attente de')) return 'warn';
  if (val === '2' || val.includes('en cours') || val.includes('traitement') || val.includes('instruction') || val.includes('دراسة')) return 'warn';
  if (val === '3' || val.includes('valid') || val.includes('مقبول') || val.includes('approuv')) return 'success';
  if (val === '4' || val.includes('rejet') || val.includes('مرفوض') || val.includes('refus')) return 'danger';
  if (val === '5' || val.includes('complément') || val.includes('استكمال') || val.includes('تكميل')) return 'info';
  if (val === '10' || val.includes('paiement') || val.includes('دفّع') || val.includes('الدفع')) return 'success';
  return 'secondary';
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

export function getVoirieStatusLabel(status: string | undefined, isAr: boolean): string {
  if (!status || status === 'NON_REQUISE') return isAr ? 'غير مطلوبة' : 'Non requise';
  switch (status.toUpperCase()) {
    case 'REQUISE':
      return isAr ? 'مطلوبة' : 'Requise';
    case 'SOUMISE':
      return isAr ? 'تم الإيداع (قيد المراجعة)' : 'Soumise';
    case 'VALIDEE':
      return isAr ? 'تمت المصادقة' : 'Validée';
    case 'REFUSEE':
      return isAr ? 'مرفوضة' : 'Refusée';
    default:
      return status;
  }
}

export function getVoirieStatusSeverity(status: string | undefined): 'success' | 'warn' | 'danger' | 'info' | 'secondary' | 'contrast' {
  if (!status || status === 'NON_REQUISE') return 'secondary';
  switch (status.toUpperCase()) {
    case 'REQUISE': return 'warn';
    case 'SOUMISE': return 'info';
    case 'VALIDEE': return 'success';
    case 'REFUSEE': return 'danger';
    default: return 'secondary';
  }
}
