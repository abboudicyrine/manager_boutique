package com.boutiquemanager.invoice.entity;

/**
 * Status lifecycle of a supplier invoice.
 * Only VALIDEE invoices increase supplier debt and are eligible for payment allocation.
 */
public enum InvoiceStatus {
    BROUILLON,
    VALIDEE,
    ANNULEE
}
