package com.boutiquemanager.user.service;

import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.CommandLineRunner;
import org.springframework.boot.autoconfigure.condition.ConditionalOnProperty;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.util.StringUtils;

import java.time.Instant;
import java.util.Optional;

/**
 * Controlled one-time service to safely replace existing SUPER_ADMIN credentials.
 * Activated ONLY when 'app.recovery.super-admin.enabled=true'.
 * Target email defaults to cyrineaboudi6@gmail.com for development.
 * Reads recovery password directly from 'app.recovery.super-admin.password'.
 * Never logs or prints passwords.
 * Preserves the existing UUID, role, and status.
 */
@Service
@ConditionalOnProperty(name = "app.recovery.super-admin.enabled", havingValue = "true")
public class SuperAdminCredentialUpdateService implements CommandLineRunner {

    private static final Logger log = LoggerFactory.getLogger(SuperAdminCredentialUpdateService.class);

    private final UserRepository userRepository;
    private final PasswordEncoder passwordEncoder;

    @Value("${app.recovery.super-admin.email:cyrineaboudi6@gmail.com}")
    private String newEmail = "cyrineaboudi6@gmail.com";

    @Value("${app.recovery.super-admin.password:}")
    private String newPassword = "";

    public SuperAdminCredentialUpdateService(UserRepository userRepository,
                                            PasswordEncoder passwordEncoder) {
        this.userRepository = userRepository;
        this.passwordEncoder = passwordEncoder;
    }

    @Override
    @Transactional
    public void run(String... args) {
        log.info("Starting safe SUPER_ADMIN credential recovery procedure...");

        if (!StringUtils.hasText(newPassword)) {
            throw new IllegalStateException(
                    "Credential recovery failed: 'app.recovery.super-admin.password' " +
                    "must be configured in application-local.properties."
            );
        }

        if (!StringUtils.hasText(newEmail)) {
            throw new IllegalStateException(
                    "Credential recovery failed: 'app.recovery.super-admin.email' must not be empty."
            );
        }

        String normalizedEmail = newEmail.trim().toLowerCase();

        // 1. Verify exactly one SUPER_ADMIN exists
        Optional<User> superAdminOptional = userRepository.findByRole(UserRole.SUPER_ADMIN);
        if (superAdminOptional.isEmpty()) {
            throw new IllegalStateException("Credential recovery failed: No SUPER_ADMIN account found in database.");
        }

        User superAdmin = superAdminOptional.get();

        // 2. Check if new email is already used by a different user
        Optional<User> existingUserWithEmail = userRepository.findByEmail(normalizedEmail);
        if (existingUserWithEmail.isPresent() && !existingUserWithEmail.get().getId().equals(superAdmin.getId())) {
            throw new IllegalStateException(
                    "Credential recovery failed: Email '" + normalizedEmail + "' is already assigned to another user."
            );
        }

        // 3. Update credentials while strictly preserving UUID, role, and active status
        superAdmin.setEmail(normalizedEmail);
        superAdmin.setPasswordHash(passwordEncoder.encode(newPassword.trim()));
        superAdmin.setRole(UserRole.SUPER_ADMIN);
        superAdmin.setStatus(UserStatus.ACTIVE);
        superAdmin.setUpdatedAt(Instant.now());

        userRepository.save(superAdmin);

        log.info("SUPER_ADMIN credentials successfully updated for UUID: [{}]. Account status remains ACTIVE.",
                superAdmin.getId());
    }

    public void setNewEmail(String newEmail) {
        this.newEmail = newEmail;
    }

    public void setNewPassword(String newPassword) {
        this.newPassword = newPassword;
    }

    public String getNewEmail() {
        return newEmail;
    }
}
