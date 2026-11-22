package com.boutiquemanager.ocr.repository;

import com.boutiquemanager.ocr.entity.OcrExtraction;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.Optional;
import java.util.UUID;

@Repository
public interface OcrExtractionRepository extends JpaRepository<OcrExtraction, UUID> {

    Optional<OcrExtraction> findByIdAndTenantId(UUID id, UUID tenantId);

    Optional<OcrExtraction> findByTenantIdAndInvoicePhotoId(UUID tenantId, UUID invoicePhotoId);
}
