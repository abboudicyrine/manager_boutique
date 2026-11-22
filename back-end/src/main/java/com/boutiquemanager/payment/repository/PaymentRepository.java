package com.boutiquemanager.payment.repository;

import com.boutiquemanager.payment.entity.Payment;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

@Repository
public interface PaymentRepository extends JpaRepository<Payment, UUID> {

    Page<Payment> findAllByTenantId(UUID tenantId, Pageable pageable);

    Optional<Payment> findByIdAndTenantId(UUID id, UUID tenantId);

    List<Payment> findByTenantIdAndSupplierId(UUID tenantId, UUID supplierId);
}
