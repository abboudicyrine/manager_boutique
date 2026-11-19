import { getNotificationCategory } from './branchement-notification.model';

export interface UnifiedNotification {
  id: string;
  sourceType: string;
  titleFr: string;
  titleAr: string;
  messageFr: string;
  messageAr: string;
  createdAt?: string;
  legacyDate?: string;
  demandeId?: string;
  numeroDemande?: string;
  eventType?: string;
  actionType?: string;
  actionTargetId?: string;
  isRead: boolean;
  readAt?: string;
  legacyLu?: string;
  document?: string;
  emailSent?: boolean;
  complementSubmitted?: boolean;
}

export interface MessageCenterItem {
  threadId: string;
  targetReference: string;
  subject: string;
  latestMessagePreview: string;
  latestMessageAtUtc: string;
  latestMessageSender: string;
  unreadCount: number;
}

export { getNotificationCategory };
