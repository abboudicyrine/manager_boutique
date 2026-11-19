export type CommunicationType = 'TEXT' | 'ATTACHMENT' | 'PAYMENT';
export type CommunicationStatus = 'DRAFT' | 'SENT' | 'READ' | 'RESPONDED' | 'CLOSED';

export interface CommunicationAttachment {
  id: string;
  fileName: string;
  mimeType: string;
  size: number;
  createdAtUtc: string;
}

export interface CommunicationMessage {
  id: string;
  threadId: string;
  senderType: 'AGENT' | 'CITIZEN';
  senderLogin: string;
  senderDisplayName: string;
  body: string;
  createdAtUtc: string;
  attachments: CommunicationAttachment[];
  isEdited?: boolean;
  editedAtUtc?: string;
  editedBy?: string;
}

export interface PaymentContext {
  demandeId: string;
  quoteId: string;
  paymentState: string;
}

export interface CommunicationThread {
  id: string;
  type: CommunicationType;
  subject: string;
  targetType: string;
  targetId: string;
  targetReference: string;
  citizenLogin: string;
  citizenDisplayName: string;
  status: CommunicationStatus;
  createdByLogin: string;
  createdByDisplayName: string;
  createdAtUtc: string;
  updatedAtUtc: string;
  readAtUtc?: string;
  closedAtUtc?: string;
  closedByLogin?: string;
  paymentContext?: PaymentContext;
  messages: CommunicationMessage[];
}
