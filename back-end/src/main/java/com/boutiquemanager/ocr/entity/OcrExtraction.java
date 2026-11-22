package com.boutiquemanager.ocr.entity;

import jakarta.persistence.*;
import lombok.*;

import java.math.BigDecimal;
import java.time.Instant;
import java.time.LocalDate;
import java.util.UUID;

/**
 * OCR extraction candidate entity.
 * Provides suggestions (supplier, invoice number, date, amount) for human review and validation.
 * Belongs strictly to a tenant via tenantId.
 */
@Entity
@Table(name = "ocr_extractions")
@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@EqualsAndHashCode(of = "id")
public class OcrExtraction {

    @Id
    @GeneratedValue(strategy = GenerationType.UUID)
    private UUID id;

    @Column(name = "tenant_id", nullable = false)
    private UUID tenantId;

    @Column(name = "invoice_photo_id", nullable = false)
    private UUID invoicePhotoId;

    @Enumerated(EnumType.STRING)
    @Column(name = "statut_traitement", nullable = false, length = 50)
    @Builder.Default
    private OcrProcessingStatus statutTraitement = OcrProcessingStatus.PENDING;

    @Enumerated(EnumType.STRING)
    @Column(name = "statut_revue", nullable = false, length = 50)
    @Builder.Default
    private OcrReviewStatus statutRevue = OcrReviewStatus.PENDING_REVIEW;

    @Column(name = "fournisseur_propose")
    private String fournisseurPropose;

    @Column(name = "numero_propose", length = 100)
    private String numeroPropose;

    @Column(name = "date_proposee")
    private LocalDate dateProposee;

    @Column(name = "montant_propose", precision = 18, scale = 3)
    private BigDecimal montantPropose;

    @Column(name = "texte_brut", columnDefinition = "TEXT")
    private String texteBrut;

    @Column(name = "validated_by_user_id")
    private UUID validatedByUserId;

    @Column(name = "reviewed_at")
    private Instant reviewedAt;

    @Column(name = "created_at", nullable = false, updatable = false)
    private Instant createdAt;

    @Column(name = "updated_at", nullable = false)
    private Instant updatedAt;

    @PrePersist
    public void prePersist() {
        Instant now = Instant.now();
        if (createdAt == null) {
            createdAt = now;
        }
        if (updatedAt == null) {
            updatedAt = now;
        }
    }

    @PreUpdate
    public void preUpdate() {
        updatedAt = Instant.now();
    }
}
