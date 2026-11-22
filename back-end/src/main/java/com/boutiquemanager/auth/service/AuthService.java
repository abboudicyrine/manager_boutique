package com.boutiquemanager.auth.service;

import com.boutiquemanager.auth.dto.LoginRequest;
import com.boutiquemanager.auth.dto.LoginResponse;
import com.boutiquemanager.auth.dto.UserMeResponse;
import com.boutiquemanager.common.exception.AccountSuspendedException;
import com.boutiquemanager.security.JwtTokenProvider;
import com.boutiquemanager.tenant.entity.Tenant;
import com.boutiquemanager.tenant.entity.TenantStatus;
import com.boutiquemanager.tenant.repository.TenantRepository;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import org.springframework.security.authentication.BadCredentialsException;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.stereotype.Service;
import org.springframework.transaction.annotation.Transactional;

import java.util.UUID;

@Service
@Transactional(readOnly = true)
public class AuthService {

    private final UserRepository userRepository;
    private final TenantRepository tenantRepository;
    private final PasswordEncoder passwordEncoder;
    private final JwtTokenProvider jwtTokenProvider;

    public AuthService(UserRepository userRepository,
                       TenantRepository tenantRepository,
                       PasswordEncoder passwordEncoder,
                       JwtTokenProvider jwtTokenProvider) {
        this.userRepository = userRepository;
        this.tenantRepository = tenantRepository;
        this.passwordEncoder = passwordEncoder;
        this.jwtTokenProvider = jwtTokenProvider;
    }

    public LoginResponse login(LoginRequest request) {
        String normalizedEmail = request.getEmail() != null ? request.getEmail().trim().toLowerCase() : "";

        User user = userRepository.findByEmail(normalizedEmail)
                .orElseThrow(() -> new BadCredentialsException("Email ou mot de passe incorrect"));

        if (user.getStatus() == UserStatus.SUSPENDED) {
            throw new AccountSuspendedException("Ce compte est suspendu. Veuillez contacter l'administrateur.");
        }

        if (!passwordEncoder.matches(request.getPassword(), user.getPasswordHash())) {
            throw new BadCredentialsException("Email ou mot de passe incorrect");
        }

        // Validate tenant status and association according to role
        if (user.getRole() == UserRole.ADMIN_BOUTIQUE) {
            if (user.getTenantId() == null) {
                throw new AccountSuspendedException("Ce compte n'est associé à aucune boutique.");
            }

            Tenant tenant = tenantRepository.findById(user.getTenantId())
                    .orElseThrow(() -> new AccountSuspendedException("Boutique introuvable pour ce compte."));

            if (tenant.getStatut() == TenantStatus.SUSPENDED) {
                throw new AccountSuspendedException("Cette boutique est suspendue. Veuillez contacter l'administrateur.");
            }
            if (tenant.getStatut() == TenantStatus.ARCHIVED) {
                throw new AccountSuspendedException("Cette boutique est archivée. Veuillez contacter l'administrateur.");
            }
            if (tenant.getStatut() != TenantStatus.ACTIVE) {
                throw new AccountSuspendedException("Cette boutique n'est pas active.");
            }
        } else if (user.getRole() == UserRole.SUPER_ADMIN) {
            if (user.getTenantId() != null) {
                throw new IllegalStateException("Le Super Admin ne doit pas avoir de tenant associé.");
            }
        }

        String token = jwtTokenProvider.generateToken(user);

        return LoginResponse.builder()
                .accessToken(token)
                .tokenType("Bearer")
                .expiresIn(jwtTokenProvider.getExpirationMs() / 1000)
                .userId(user.getId())
                .tenantId(user.getTenantId())
                .email(user.getEmail())
                .role(user.getRole())
                .preferredLanguage(user.getLanguePreferee())
                .build();
    }

    public UserMeResponse getCurrentUser(UUID userId) {
        User user = userRepository.findById(userId)
                .orElseThrow(() -> new BadCredentialsException("Utilisateur non trouvé"));

        if (user.getStatus() == UserStatus.SUSPENDED) {
            throw new AccountSuspendedException("Ce compte est suspendu.");
        }

        if (user.getRole() == UserRole.ADMIN_BOUTIQUE) {
            if (user.getTenantId() == null) {
                throw new AccountSuspendedException("Ce compte n'est associé à aucune boutique.");
            }

            Tenant tenant = tenantRepository.findById(user.getTenantId())
                    .orElseThrow(() -> new AccountSuspendedException("Boutique introuvable pour ce compte."));

            if (tenant.getStatut() != TenantStatus.ACTIVE) {
                throw new AccountSuspendedException("Cette boutique n'est pas active ou est suspendue.");
            }
        }

        return UserMeResponse.builder()
                .id(user.getId())
                .tenantId(user.getTenantId())
                .nomComplet(user.getNomComplet())
                .email(user.getEmail())
                .telephone(user.getTelephone())
                .role(user.getRole())
                .status(user.getStatus())
                .languePreferee(user.getLanguePreferee())
                .build();
    }
}
