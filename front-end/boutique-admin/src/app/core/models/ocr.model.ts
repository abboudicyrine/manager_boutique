/**
 * OCR extraction processing status (engine execution state).
 */
export type OcrProcessingStatus = 'PENDING' | 'SUCCESS' | 'FAILED';

/**
 * Human review status of the OCR suggestions.
 * OCR results never validate an invoice automatically.
 */
export type OcrReviewStatus = 'PENDING_REVIEW' | 'ACCEPTED' | 'REJECTED';

/**
 * OCR extraction suggestion DTO.
 * Scope limited in V1 to: supplier name, invoice number, invoice date, and total TTC.
 * Isolated strictly by tenantId.
 */
export interface OcrExtractionDto {
  id: string; // UUID
  tenantId: string; // UUID
  invoicePhotoId: string; // UUID
  statutTraitement: OcrProcessingStatus;
  statutRevue: OcrReviewStatus;
  fournisseurPropose?: string | null;
  numeroPropose?: string | null;
  dateProposee?: string | null; // YYYY-MM-DD
  montantPropose?: string | null; // Formatted numeric string e.g. "125.500"
  texteBrut?: string | null;
  validatedByUserId?: string | null;
  reviewedAt?: string | null; // ISO-8601 UTC
  createdAt: string; // ISO-8601 UTC
  updatedAt: string; // ISO-8601 UTC
}

/**
 * Request payload for submitting human review of OCR extraction suggestions.
 */
export interface ReviewOcrRequest {
  statutRevue: 'ACCEPTED' | 'REJECTED';
  fournisseurPropose?: string;
  numeroPropose?: string;
  dateProposee?: string; // YYYY-MM-DD
  montantPropose?: string; // Formatted numeric string
}
