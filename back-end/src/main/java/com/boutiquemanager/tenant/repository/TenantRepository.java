package com.boutiquemanager.tenant.repository;

import com.boutiquemanager.tenant.entity.Tenant;
import com.boutiquemanager.tenant.entity.TenantStatus;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

@Repository
public interface TenantRepository extends JpaRepository<Tenant, UUID> {

    Optional<Tenant> findByCode(String code);

    List<Tenant> findByStatut(TenantStatus statut);

    boolean existsByCode(String code);
}
