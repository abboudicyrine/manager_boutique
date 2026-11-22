package com.boutiquemanager.subscription.entity;

import jakarta.persistence.*;
import lombok.*;

import java.time.Instant;
import java.time.LocalDate;
import java.util.UUID;

/**
 * Boutique subscription period entity.
 * Belongs strictly to a tenant (boutique).
 * Subscription periods are managed manually by the SUPER_ADMIN.
 * All historical periods are retained.
 * An active period satisfies: dateDebut <= currentDate < dateFinExclusive AND revokedAt IS NULL.
 */
@Entity
@Table(name = "subscriptions")
@Getter
@Setter
@NoArgsConstructor
@AllArgsConstructor
@Builder
@EqualsAndHashCode(of = "id")
public class Subscription {

    @Id
    @GeneratedValue(strategy = GenerationType.UUID)
    private UUID id;

    @Column(name = "tenant_id", nullable = false)
    private UUID tenantId;

    @Column(name = "date_debut", nullable = false)
    private LocalDate dateDebut;

    @Column(name = "date_fin_exclusive", nullable = false)
    private LocalDate dateFinExclusive;

    @Column(name = "duree_mois", nullable = false)
    private Integer dureeMois;

    @Column(name = "activated_by_user_id", nullable = false)
    private UUID activatedByUserId;

    @Column(name = "revoked_at")
    private Instant revokedAt;

    @Column(name = "note", columnDefinition = "TEXT")
    private String note;

    @Column(name = "created_at", nullable = false, updatable = false)
    private Instant createdAt;

    @PrePersist
    public void prePersist() {
        if (createdAt == null) {
            createdAt = Instant.now();
        }
    }

    /**
     * Helper to verify if this subscription period is active on a given date.
     */
    public boolean isCurrentlyActive(LocalDate date) {
        if (revokedAt != null || date == null) {
            return false;
        }
        return !date.isBefore(dateDebut) && date.isBefore(dateFinExclusive);
    }
}
