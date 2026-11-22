package com.boutiquemanager.invoice.entity;

import jakarta.persistence.*;
import lombok.*;

import java.time.Instant;
import java.util.UUID;

/**
 * Invoice photo / PDF document metadata entity.
 * An invoice can have multiple attached photos or PDFs.
 * Actual files are stored securely in local private directory uploads/{tenantId}/invoices/{invoiceId}/.
 */
@Entity
@Table(name = "invoice_photos")
@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@EqualsAndHashCode(of = "id")
public class InvoicePhoto {

    @Id
    @GeneratedValue(strategy = GenerationType.UUID)
    private UUID id;

    @Column(name = "tenant_id", nullable = false)
    private UUID tenantId;

    @Column(name = "invoice_id", nullable = false)
    private UUID invoiceId;

    @Column(name = "nom_original", nullable = false)
    private String nomOriginal;

    @Column(name = "chemin_relatif", nullable = false, length = 500)
    private String cheminRelatif;

    @Column(name = "mime_type", nullable = false, length = 100)
    private String mimeType;

    @Column(name = "taille_octets", nullable = false)
    private long tailleOctets;

    @Column(name = "uploaded_by_user_id", nullable = false)
    private UUID uploadedByUserId;

    @Column(name = "created_at", nullable = false, updatable = false)
    private Instant createdAt;

    @PrePersist
    public void prePersist() {
        if (createdAt == null) {
            createdAt = Instant.now();
        }
    }
}
