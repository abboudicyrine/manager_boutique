package com.boutiquemanager.invoice.repository;

import com.boutiquemanager.invoice.entity.InvoicePhoto;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

@Repository
public interface InvoicePhotoRepository extends JpaRepository<InvoicePhoto, UUID> {

    List<InvoicePhoto> findAllByTenantIdAndInvoiceId(UUID tenantId, UUID invoiceId);

    Optional<InvoicePhoto> findByIdAndTenantId(UUID id, UUID tenantId);
}
