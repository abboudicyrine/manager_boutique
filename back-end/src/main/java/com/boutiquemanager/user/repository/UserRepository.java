package com.boutiquemanager.user.repository;

import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

@Repository
public interface UserRepository extends JpaRepository<User, UUID> {

    Optional<User> findByEmail(String email);

    Optional<User> findByRole(UserRole role);

    List<User> findByTenantId(UUID tenantId);

    boolean existsByRole(UserRole role);

    boolean existsByEmail(String email);

    boolean existsByTenantId(UUID tenantId);
}
