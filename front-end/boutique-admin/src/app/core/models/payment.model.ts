import { PaymentAllocationDto, CreatePaymentAllocationRequest } from './payment-allocation.model';

/**
 * Payment method.
 * In Boutique Manager V1, payments to suppliers are strictly CASH.
 */
export type PaymentMethod = 'CASH';

/**
 * Payment status.
 * In V1, payments are confirmed upon creation or can be cancelled with an audit trail.
 */
export type PaymentStatus = 'CONFIRME' | 'ANNULE';

/**
 * Payment DTO representing a cash disbursement to a supplier.
 * Fully allocated across one or more validated invoices of the same supplier.
 * Isolated strictly by tenantId.
 */
export interface PaymentDto {
  id: string; // UUID
  tenantId: string; // UUID
  supplierId: string; // UUID
  supplierNom?: string;
  dateVersement: string; // YYYY-MM-DD
  montant: string; // Formatted numeric string e.g. "200.000"
  methode: PaymentMethod; // Always 'CASH'
  statut: PaymentStatus;
  notes?: string | null;
  createdByUserId: string; // UUID
  createdAt: string; // ISO-8601 UTC
  allocations?: PaymentAllocationDto[];
}

/**
 * Request payload for creating a confirmed cash payment.
 * Rule: Sum of allocation amounts must exactly equal the payment montant.
 */
export interface CreatePaymentRequest {
  supplierId: string;
  dateVersement: string; // YYYY-MM-DD
  montant: string; // Formatted numeric string e.g. "200.000"
  notes?: string;
  allocations: CreatePaymentAllocationRequest[];
}
