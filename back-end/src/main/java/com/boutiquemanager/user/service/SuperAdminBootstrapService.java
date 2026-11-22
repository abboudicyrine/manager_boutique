package com.boutiquemanager.user.service;

import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.beans.factory.annotation.Value;
import org.springframework.boot.ApplicationArguments;
import org.springframework.boot.ApplicationRunner;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;
import org.springframework.util.StringUtils;

/**
 * Super Admin account bootstrap runner.
 * Securely seeds the unique SUPER_ADMIN account if absent.
 * Respects the PostgreSQL single SUPER_ADMIN unique partial index.
 */
@Service
public class SuperAdminBootstrapService implements ApplicationRunner {

    private static final Logger log = LoggerFactory.getLogger(SuperAdminBootstrapService.class);

    private final UserRepository userRepository;
    private final PasswordEncoder passwordEncoder;

    @Value("${app.bootstrap.super-admin.email:}")
    private String bootstrapEmail;

    @Value("${app.bootstrap.super-admin.password:}")
    private String bootstrapPassword;

    @Value("${app.bootstrap.super-admin.nom-complet:Super Administrateur}")
    private String bootstrapNomComplet;

    public SuperAdminBootstrapService(UserRepository userRepository,
                                     PasswordEncoder passwordEncoder) {
        this.userRepository = userRepository;
        this.passwordEncoder = passwordEncoder;
    }

    @Override
    @Transactional
    public void run(ApplicationArguments args) {
        if (userRepository.existsByRole(UserRole.SUPER_ADMIN)) {
            log.info("Super Admin account is already present in the database. Bootstrap skipped.");
            return;
        }

        if (!StringUtils.hasText(bootstrapEmail) || !StringUtils.hasText(bootstrapPassword)) {
            throw new IllegalStateException(
                    "Le compte SUPER_ADMIN initial est introuvable et les variables d'environnement requises " +
                    "(SUPER_ADMIN_EMAIL, SUPER_ADMIN_PASSWORD) ne sont pas configurées. " +
                    "Veuillez définir ces variables pour initialiser le système de façon sécurisée."
            );
        }

        String normalizedEmail = bootstrapEmail.trim().toLowerCase();

        User superAdmin = User.builder()
                .nomComplet(bootstrapNomComplet)
                .email(normalizedEmail)
                .passwordHash(passwordEncoder.encode(bootstrapPassword.trim()))
                .role(UserRole.SUPER_ADMIN)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();

        userRepository.save(superAdmin);
        log.info("Super Admin account successfully bootstrapped with email: {}", normalizedEmail);
    }
}
