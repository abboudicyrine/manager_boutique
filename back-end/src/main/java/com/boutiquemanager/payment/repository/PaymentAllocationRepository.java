package com.boutiquemanager.payment.repository;

import com.boutiquemanager.payment.entity.PaymentAllocation;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.UUID;

@Repository
public interface PaymentAllocationRepository extends JpaRepository<PaymentAllocation, UUID> {

    List<PaymentAllocation> findAllByTenantIdAndPaymentId(UUID tenantId, UUID paymentId);

    List<PaymentAllocation> findAllByTenantIdAndInvoiceId(UUID tenantId, UUID invoiceId);
}
