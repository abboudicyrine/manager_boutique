export interface BranchementNotification {
  id: string;
  userLogin: string;
  demandeId: string;
  numeroDemande: string;
  eventType: string;
  titleFr: string;
  titleAr: string;
  messageFr: string;
  messageAr: string;
  actionType: string;
  actionTargetId: string;
  isRead: boolean;
  readAt?: string;
  createdAt: string;
  portalCreated: boolean;
  emailSent: boolean;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
}

export type NotificationCategory = 'INFORMATION' | 'ACTION_REQUIRED' | 'SUCCESS' | 'WARNING' | 'ERROR' | 'PAYMENT';

export function getNotificationCategory(eventType: string): NotificationCategory {
  switch (eventType?.toUpperCase()) {
    case 'SOUMISE':
    case 'ENQUETE_EN_COURS':
    case 'DEBUT_TRAVAUX':
    case 'FIN_TRAVAUX':
      return 'INFORMATION';
    case 'VALIDEE':
    case 'DEMANDE_CLOTUREE':
      return 'SUCCESS';
    case 'COMPLEMENT_DEMANDE':
    case 'VOIRIE_REQUISE':
    case 'ENGAGEMENT_PAIEMENT_REQUIS':
      return 'ACTION_REQUIRED';
    case 'REJETEE':
    case 'TECHNIQUEMENT_NON_RACCORDABLE':
    case 'VOIRIE_REFUSEE':
    case 'DEMANDE_ANNULEE':
      return 'ERROR';
    case 'RAPPEL_DELAI_1_MOIS':
    case 'RAPPEL_DELAI_2_MOIS':
    case 'RAPPEL_DELAI_3_MOIS':
      return 'WARNING';
    case 'DEVIS_DISPONIBLE':
    case 'CHOIX_MODE_PAIEMENT':
    case 'DEVIS_ACTUALISE':
      return 'PAYMENT';
    default:
      return 'INFORMATION';
  }
}

export interface NotificationAction {
  labelKey: string;
  icon: string;
  route: string[];
  queryParams?: { [key: string]: string };
  hasAction: boolean;
}

export function getNotificationAction(notif: {
  eventType?: string;
  actionType?: string;
  actionTargetId?: string;
  demandeId?: string;
  complementSubmitted?: boolean;
}): NotificationAction {
  const targetId = notif.actionTargetId || notif.demandeId;
  const event = notif.eventType?.toUpperCase();
  const action = notif.actionType?.toUpperCase();

  if (!targetId) {
    return {
      labelKey: 'notifications.view_request',
      icon: 'pi pi-eye',
      route: [],
      hasAction: false
    };
  }

  // 0. COMMUNICATION_RECEIVED / OPEN_COMMUNICATION
  if (
    event === 'COMMUNICATION_RECEIVED' ||
    action === 'OPEN_COMMUNICATION'
  ) {
    return {
      labelKey: 'notifications.actions.openCommunication',
      icon: 'pi pi-envelope',
      route: ['/communications', targetId],
      hasAction: true
    };
  }

  // 1. VOIRIE_REQUISE / VOIRIE_REFUSEE / VOIRIE_UPLOAD
  if (
    event === 'VOIRIE_REQUISE' ||
    event === 'VOIRIE_REFUSEE' ||
    action === 'VOIRIE_UPLOAD' ||
    action === 'UPLOAD_VOIRIE'
  ) {
    return {
      labelKey: event === 'VOIRIE_REFUSEE' ? 'notifications.view_details' : 'notifications.upload_documents',
      icon: 'pi pi-file-arrow-up',
      route: ['/branchement/suivi'],
      queryParams: { id: targetId, section: 'voirie' },
      hasAction: true
    };
  }

  // 2. COMPLEMENT_DEMANDE
  if (event === 'COMPLEMENT_DEMANDE' || action === 'UPLOAD_COMPLEMENTARY_DOCUMENTS') {
    if (notif.complementSubmitted) {
      return {
        labelKey: 'notifications.view_request',
        icon: 'pi pi-eye',
        route: ['/branchement/suivi'],
        queryParams: { id: targetId },
        hasAction: true
      };
    }
    return {
      labelKey: 'notifications.upload_documents',
      icon: 'pi pi-upload',
      route: ['/branchement/suivi'],
      queryParams: { id: targetId },
      hasAction: true
    };
  }

  // 2. SOUMISE
  if (event === 'SOUMISE' || action === 'VIEW_REQUEST') {
    return {
      labelKey: 'notifications.view_request',
      icon: 'pi pi-eye',
      route: ['/branchement/suivi'],
      queryParams: { id: targetId },
      hasAction: true
    };
  }

  // 3. PAIEMENT_DEVIS / DEVIS_DISPONIBLE / PAY_QUOTE / CHOIX_MODE_PAIEMENT
  if (
    event === 'PAIEMENT_DEVIS' ||
    event === 'DEVIS_DISPONIBLE' ||
    action === 'PAY_QUOTE' ||
    action === 'CHOIX_MODE_PAIEMENT'
  ) {
    return {
      labelKey: 'notifications.pay_quote',
      icon: 'pi pi-credit-card',
      route: ['/branchement/paiement', targetId],
      hasAction: true
    };
  }

  // 4. REJETEE
  if (event === 'REJETEE') {
    return {
      labelKey: 'notifications.view_details',
      icon: 'pi pi-eye',
      route: ['/branchement/suivi'],
      queryParams: { id: targetId },
      hasAction: true
    };
  }

  // 5. Fallback for others if targetId exists
  return {
    labelKey: 'notifications.view_request',
    icon: 'pi pi-eye',
    route: ['/branchement/suivi'],
    queryParams: { id: targetId },
    hasAction: true
  };
}
