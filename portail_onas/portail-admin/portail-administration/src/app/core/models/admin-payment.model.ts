export interface AdminPaymentSearchCriteria {
  referenceDemande?: string;
  dateFrom?: string;
  dateTo?: string;
  paymentMethod?: string;
  status?: string;
  isProcessedByAdmin?: boolean;
  page?: number;
  pageSize?: number;
}

export interface AdminPaymentSummary {
  id: string;
  demandeId: string;
  numeroDemande: string;
  citizenLogin: string;
  sicPrestationNumber?: string;
  quoteId?: string;
  quoteType?: string;
  quoteAmount: number;
  currency: string;
  paymentMethod: string;
  status: string;
  isProcessedByAdmin: boolean;
  processedAtUtc?: string;
  processedByAdminLogin?: string;
  createdAtUtc: string;
  paymentDate?: string;
  authorizationCode?: string;
  externalTransactionId?: string;
  hasProofDocument: boolean;
  hasCommitmentDocument: boolean;
}

export interface AdminPaymentSearchResult {
  items: AdminPaymentSummary[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface FacilitySimulationSnapshotDto {
  totalAmount: number;
  firstPaymentAmount: number;
  durationYears?: number;
  creditAmount: number;
  capitalAmount: number;
  interestRate: number;
  interestAmount: number;
  installmentCount: number;
  installmentAmount: number;
}

export interface AdminPaymentDetail {
  id: string;
  demandeId: string;
  numeroDemande: string;
  citizenLogin: string;
  citizenName?: string;
  sicPrestationNumber?: string;
  quoteId?: string;
  quoteType?: string;
  quoteAmount: number;
  currency: string;
  paymentMethod: string;
  status: string;
  externalTransactionId?: string;
  authorizationCode?: string;
  cardMask?: string;
  paymentDate?: string;
  createdAtUtc: string;
  completedAtUtc?: string;
  isProcessedByAdmin: boolean;
  processedAtUtc?: string;
  processedByAdminLogin?: string;
  adminProcessingNotes?: string;
  hasProofDocument: boolean;
  proofDocumentFileName?: string;
  proofDocumentSizeBytes?: number;
  proofDocumentMimeType?: string;
  proofDocumentDateCreation?: string;
  hasCommitmentDocument: boolean;
  commitmentDocumentFileName?: string;
  commitmentDocumentSizeBytes?: number;
  facilitySimulation?: FacilitySimulationSnapshotDto;
}

export interface MarkPaymentProcessedRequest {
  notes?: string;
}

export interface MarkPaymentProcessedResult {
  success: boolean;
  alreadyProcessed: boolean;
  message: string;
  transactionId: string;
  isProcessedByAdmin: boolean;
  processedAtUtc?: string;
  processedByAdminLogin?: string;
}
