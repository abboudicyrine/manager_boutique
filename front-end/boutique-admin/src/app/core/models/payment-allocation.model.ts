/**
 * Payment allocation DTO.
 * Represents the exact portion of a cash payment assigned to a specific validated invoice.
 * Must belong to the exact same tenant and supplier as the payment.
 */
export interface PaymentAllocationDto {
  id: string; // UUID
  tenantId: string; // UUID
  supplierId: string; // UUID
  paymentId: string; // UUID
  invoiceId: string; // UUID
  invoiceNumero?: string | null;
  invoiceDate?: string | null;
  invoiceMontantTtc?: string;
  montantAffecte: string; // Formatted numeric string e.g. "50.000"
  createdAt: string; // ISO-8601 UTC
}

/**
 * Request payload for allocating part of a payment to an invoice.
 */
export interface CreatePaymentAllocationRequest {
  invoiceId: string; // UUID of validated invoice
  montantAffecte: string; // Formatted numeric string e.g. "50.000"
}
