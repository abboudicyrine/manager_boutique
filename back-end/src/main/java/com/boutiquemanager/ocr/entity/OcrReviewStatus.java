package com.boutiquemanager.ocr.entity;

/**
 * Human review status for OCR extraction suggestions.
 * An extraction requires human validation before invoice fields are confirmed.
 */
public enum OcrReviewStatus {
    PENDING_REVIEW,
    ACCEPTED,
    REJECTED
}
