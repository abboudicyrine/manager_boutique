export type QuoteType = 'FULL_WORKS' | 'TECHNICAL_SUPPORT';

export type PaymentMethod =
  | 'WEB_CLICK_TO_PAY'
  | 'BANK_TRANSFER'
  | 'CCP_TRANSFER'
  | 'FACILITY';

export type PaymentStatus =
  | 'DRAFT'
  | 'PENDING'
  | 'REDIRECTED'
  | 'AWAITING_PROOF_VALIDATION'
  | 'AWAITING_COMMITMENT'
  | 'AWAITING_FIRST_INSTALLMENT'
  | 'SUCCEEDED'
  | 'FAILED'
  | 'REJECTED'
  | 'CANCELLED'
  | 'EXPIRED';

export interface QuoteOption {
  id: string;
  reference?: string;
  type: QuoteType;
  amount: number;
  currency: 'TND';
  generatedAt?: string;
  expiresAt?: string;
  pdfAvailable: boolean;
  selectable: boolean;
  officeValidated?: boolean;
  isPaid?: boolean;
}

export interface PaymentQuoteContext {
  demandeId: string;
  numeroDemande: string;
  nature?: string;
  categorie?: string;
  currentStatus: string;
  quoteStatus: string;
  expired: boolean;
  officeValidated: boolean;
  customerCategory: string;
  sonedeIndividual: boolean;
  facilityEligible: boolean;
  awaitingOfflineProofValidation?: boolean;
  pendingOfflinePayment?: PendingOfflinePayment;
  paidOfflinePayment?: PendingOfflinePayment;
  quotes: QuoteOption[];
  allowedPaymentMethods: PaymentMethod[];
  facilityCommitment?: FacilityCommitmentDto;
  propertyAddress?: string;
  ownerName?: string;
  ownerFirstName?: string;
  ownerLastName?: string;
  ownerCin?: string;
  ownerAddress?: string;
  sonedeReference?: string;
  dateDemande?: string;
  district?: string;
  directionRegionale?: string;
}

export interface PendingOfflinePayment {
  transactionId: string;
  paymentMethod: string;
  reference: string;
  amount: number;
  currency: string;
  quoteId: string;
  quoteType: string;
  createdAtUtc: string;
}

export interface FacilitySimulationRequest {
  demandeId: string;
  quoteId: string;
  firstPaymentAmount: number;
  durationYears: number;
}

export interface QuarterlyInstallment {
  installmentNumber: number;
  labelFr: string;
  labelAr: string;
  capitalAmount: number;
  interestAmount: number;
  totalAmount: number;
}

export interface FacilitySimulationResult {
  totalAmount: number;
  firstPaymentAmount: number;
  durationYears: number;
  creditAmount: number;
  capitalAmount: number;
  interestRate?: number | null;
  interestAmount: number;
  installmentCount: number;
  installmentAmount: number;
  minimumFirstPayment?: number | null;
  valid: boolean;
  validationMessages: string[];
  quarterlyDetails?: QuarterlyInstallment[];
}

export interface FacilityCommitmentDto {
  id?: string;
  demandeId?: string;
  quoteId?: string;
  fileName?: string;
  contentType?: string;
  size?: number;
  uploadedAtUtc?: string;
  status?: string;
  firstPaymentAmount?: number;
  durationYears?: number;
}

export interface FacilityValidationResultDto {
  success: boolean;
  transactionId?: string;
  demandeId?: string;
  numeroDemande?: string;
  quoteId?: string;
  status?: string;
  etat?: string;
  statutPaiement?: string;
  validatedAtUtc?: string;
  firstPaymentAmount?: number;
  durationYears?: number;
  alreadyValidated?: boolean;
  message?: string;
}

