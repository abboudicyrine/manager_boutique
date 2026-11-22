package com.boutiquemanager.supplier.repository;

import com.boutiquemanager.supplier.entity.Supplier;
import org.springframework.data.domain.Page;
import org.springframework.data.domain.Pageable;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

@Repository
public interface SupplierRepository extends JpaRepository<Supplier, UUID> {

    Page<Supplier> findAllByTenantId(UUID tenantId, Pageable pageable);

    List<Supplier> findByTenantIdAndActifTrue(UUID tenantId);

    Optional<Supplier> findByIdAndTenantId(UUID id, UUID tenantId);

    boolean existsByTenantIdAndNom(UUID tenantId, String nom);
}
