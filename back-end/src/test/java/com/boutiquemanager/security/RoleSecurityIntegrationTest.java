package com.boutiquemanager.security;

import com.boutiquemanager.tenant.entity.Tenant;
import com.boutiquemanager.tenant.entity.TenantStatus;
import com.boutiquemanager.tenant.repository.TenantRepository;
import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.test.context.TestPropertySource;
import org.springframework.test.util.ReflectionTestUtils;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.test.web.servlet.setup.MockMvcBuilders;
import org.springframework.web.context.WebApplicationContext;

import java.util.UUID;

import static org.springframework.security.test.web.servlet.setup.SecurityMockMvcConfigurers.springSecurity;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@SpringBootTest
@ActiveProfiles("test")
@TestPropertySource(properties = {
        "app.bootstrap.super-admin.email=superadmin-roles@test.com",
        "app.bootstrap.super-admin.password=SuperSecretPassword123!",
        "app.bootstrap.super-admin.nom-complet=Super Admin Role Test"
})
class RoleSecurityIntegrationTest {

    @Autowired
    private WebApplicationContext context;

    @Autowired
    private UserRepository userRepository;

    @Autowired
    private TenantRepository tenantRepository;

    @Autowired
    private PasswordEncoder passwordEncoder;

    @Autowired
    private JwtTokenProvider jwtTokenProvider;

    private MockMvc mockMvc;

    @BeforeEach
    void setUp() {
        mockMvc = MockMvcBuilders
                .webAppContextSetup(context)
                .apply(springSecurity())
                .build();
    }

    @Test
    void testSuperAdminAccess_Allowed() throws Exception {
        User superAdmin = userRepository.findByRole(UserRole.SUPER_ADMIN).orElseThrow();
        String token = jwtTokenProvider.generateToken(superAdmin);

        mockMvc.perform(get("/api/super-admin/ping")
                        .header("Authorization", "Bearer " + token))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.status").value("OK"))
                .andExpect(jsonPath("$.role").value("SUPER_ADMIN"));
    }

    @Test
    void testAdminBoutiqueAccessToSuperAdminEndpoint_Forbidden() throws Exception {
        Tenant testTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Role Test")
                .code("BTQ-ROLE-TEST-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User boutiqueAdmin = User.builder()
                .tenantId(testTenant.getId())
                .nomComplet("Commercant Test")
                .email("boutique-test-" + UUID.randomUUID().toString().substring(0, 8) + "@shop.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(boutiqueAdmin);

        try {
            String token = jwtTokenProvider.generateToken(boutiqueAdmin);

            mockMvc.perform(get("/api/super-admin/ping")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isForbidden())
                    .andExpect(jsonPath("$.status").value(403));
        } finally {
            userRepository.delete(boutiqueAdmin);
            tenantRepository.delete(testTenant);
        }
    }

    @Test
    void testSuperAdminAccessToBoutiqueEndpoint_Forbidden() throws Exception {
        User superAdmin = userRepository.findByRole(UserRole.SUPER_ADMIN).orElseThrow();
        String token = jwtTokenProvider.generateToken(superAdmin);

        // Super Admin must NOT have access to private boutique admin APIs
        mockMvc.perform(get("/api/boutique/ping")
                        .header("Authorization", "Bearer " + token))
                .andExpect(status().isForbidden())
                .andExpect(jsonPath("$.status").value(403));
    }

    @Test
    void testAdminBoutiqueAccessToBoutiqueEndpoint_Allowed() throws Exception {
        Tenant testTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Business Access Test")
                .code("BTQ-BIZ-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User boutiqueAdmin = User.builder()
                .tenantId(testTenant.getId())
                .nomComplet("Commercant Business Test")
                .email("boutique-biz-" + UUID.randomUUID().toString().substring(0, 8) + "@shop.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(boutiqueAdmin);

        try {
            String token = jwtTokenProvider.generateToken(boutiqueAdmin);

            mockMvc.perform(get("/api/boutique/ping")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isOk())
                    .andExpect(jsonPath("$.status").value("OK"))
                    .andExpect(jsonPath("$.role").value("ADMIN_BOUTIQUE"))
                    .andExpect(jsonPath("$.tenantId").value(testTenant.getId().toString()));
        } finally {
            userRepository.delete(boutiqueAdmin);
            tenantRepository.delete(testTenant);
        }
    }

    @Test
    void testUnauthenticatedAccessToSuperAdminEndpoint_Unauthorized() throws Exception {
        mockMvc.perform(get("/api/super-admin/ping"))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testUnauthenticatedAccessToBoutiqueEndpoint_Unauthorized() throws Exception {
        mockMvc.perform(get("/api/boutique/ping"))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testInvalidJwtAccessToBoutiqueEndpoint_Unauthorized() throws Exception {
        mockMvc.perform(get("/api/boutique/ping")
                        .header("Authorization", "Bearer invalid.jwt.token"))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testExpiredJwtAccessToBoutiqueEndpoint_Unauthorized() throws Exception {
        JwtTokenProvider shortLivedProvider = new JwtTokenProvider();
        ReflectionTestUtils.setField(shortLivedProvider, "jwtSecret", "c3VwZXJfc2VjcmV0X2tleV9mb3JfYm91dGlxdWVfbWFuYWdlcl92MV9zZWN1cmVfMjU2X2JpdHM=");
        ReflectionTestUtils.setField(shortLivedProvider, "jwtExpirationMs", -1000L);
        shortLivedProvider.init();

        User superAdmin = userRepository.findByRole(UserRole.SUPER_ADMIN).orElseThrow();
        String expiredToken = shortLivedProvider.generateToken(superAdmin);

        mockMvc.perform(get("/api/boutique/ping")
                        .header("Authorization", "Bearer " + expiredToken))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testMismatchedTenantIdJwtAccess_Unauthorized() throws Exception {
        Tenant tenant1 = tenantRepository.save(Tenant.builder()
                .nom("Boutique Tenant 1")
                .code("BTQ-T1-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        Tenant tenant2 = tenantRepository.save(Tenant.builder()
                .nom("Boutique Tenant 2")
                .code("BTQ-T2-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User user = User.builder()
                .tenantId(tenant1.getId())
                .nomComplet("Commercant T1")
                .email("user-t1-" + UUID.randomUUID().toString().substring(0, 8) + "@shop.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(user);

        try {
            // User in DB is associated with tenant1, but token claims tenant2
            User spoofedUser = User.builder()
                    .id(user.getId())
                    .tenantId(tenant2.getId())
                    .email(user.getEmail())
                    .role(UserRole.ADMIN_BOUTIQUE)
                    .languePreferee(PreferredLanguage.FR)
                    .build();
            String spoofedToken = jwtTokenProvider.generateToken(spoofedUser);

            mockMvc.perform(get("/api/boutique/ping")
                            .header("Authorization", "Bearer " + spoofedToken))
                    .andExpect(status().isUnauthorized())
                    .andExpect(jsonPath("$.status").value(401));

            org.junit.jupiter.api.Assertions.assertNull(TenantContext.getTenantId());
        } finally {
            userRepository.delete(user);
            tenantRepository.delete(tenant1);
            tenantRepository.delete(tenant2);
        }
    }
}
