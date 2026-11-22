/**
 * Supplier invoice status.
 * - BROUILLON: draft invoice, can be edited, does not count toward debts.
 * - VALIDEE: validated invoice, counts toward supplier debts and can receive payments.
 * - ANNULEE: cancelled invoice, excluded from active calculations.
 */
export type InvoiceStatus = 'BROUILLON' | 'VALIDEE' | 'ANNULEE';

/**
 * Supplier invoice DTO.
 * Isolated strictly by tenantId.
 * Monetary values are formatted as decimal strings (3 decimal places in TND).
 */
export interface InvoiceDto {
  id: string; // UUID
  tenantId: string; // UUID
  supplierId: string; // UUID
  supplierNom?: string;
  numeroFacture?: string | null;
  dateFacture?: string | null; // YYYY-MM-DD
  dateEcheance?: string | null; // YYYY-MM-DD
  montantTtc: string; // Formatted numeric string e.g. "125.500"
  statut: InvoiceStatus;
  notes?: string | null;
  createdAt: string; // ISO-8601 UTC
  updatedAt: string; // ISO-8601 UTC
  // Dynamically calculated financial fields
  montantPaye: string; // Sum of active allocations (e.g. "50.000")
  resteAPayer: string; // montantTtc - montantPaye (e.g. "75.500")
  photosCount?: number;
}

/**
 * Request payload for creating a new invoice.
 */
export interface CreateInvoiceRequest {
  supplierId: string;
  numeroFacture?: string;
  dateFacture?: string; // YYYY-MM-DD
  dateEcheance?: string; // YYYY-MM-DD
  montantTtc: string; // Formatted numeric string e.g. "125.500"
  notes?: string;
}

/**
 * Request payload for updating an existing invoice (when in BROUILLON status).
 */
export interface UpdateInvoiceRequest {
  supplierId?: string;
  numeroFacture?: string;
  dateFacture?: string;
  dateEcheance?: string;
  montantTtc?: string;
  notes?: string;
}
