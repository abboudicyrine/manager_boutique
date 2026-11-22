/**
 * Supplier DTO representing a business partner / supplier.
 * Isolated strictly by tenantId.
 */
export interface SupplierDto {
  id: string; // UUID
  tenantId: string; // UUID
  nom: string;
  telephone?: string | null;
  email?: string | null;
  adresse?: string | null;
  notes?: string | null;
  actif: boolean;
  createdAt: string; // ISO-8601 UTC
  updatedAt: string; // ISO-8601 UTC
  // Financial summaries (formatted as decimal strings with 3 decimals in TND)
  totalFactureTtc?: string;
  totalPaye?: string;
  resteAPayer?: string;
}

/**
 * Request payload for creating a new supplier.
 */
export interface CreateSupplierRequest {
  nom: string;
  telephone?: string;
  email?: string;
  adresse?: string;
  notes?: string;
}

/**
 * Request payload for updating an existing supplier.
 */
export interface UpdateSupplierRequest {
  nom: string;
  telephone?: string;
  email?: string;
  adresse?: string;
  notes?: string;
  actif?: boolean;
}
