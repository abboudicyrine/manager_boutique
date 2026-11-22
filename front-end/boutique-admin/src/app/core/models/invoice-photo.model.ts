/**
 * Invoice photo / PDF document metadata DTO.
 * Each invoice may have multiple attached photos or PDF documents.
 * Files are kept private in uploads/{tenantId}/invoices/{invoiceId}/.
 */
export interface InvoicePhotoDto {
  id: string; // UUID
  tenantId: string; // UUID
  invoiceId: string; // UUID
  nomOriginal: string;
  mimeType: string;
  tailleOctets: number;
  uploadedByUserId: string; // UUID
  createdAt: string; // ISO-8601 UTC
  downloadUrl?: string;
  previewUrl?: string;
}
