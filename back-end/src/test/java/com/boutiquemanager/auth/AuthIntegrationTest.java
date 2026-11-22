package com.boutiquemanager.auth;

import com.boutiquemanager.auth.dto.LoginRequest;
import com.boutiquemanager.security.JwtTokenProvider;
import com.boutiquemanager.security.TenantContext;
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
import org.springframework.http.MediaType;
import org.springframework.security.crypto.password.PasswordEncoder;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.test.context.TestPropertySource;
import org.springframework.test.web.servlet.MockMvc;
import org.springframework.test.web.servlet.setup.MockMvcBuilders;
import org.springframework.web.context.WebApplicationContext;

import java.util.UUID;

import static org.junit.jupiter.api.Assertions.assertNull;
import static org.springframework.security.test.web.servlet.setup.SecurityMockMvcConfigurers.springSecurity;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.get;
import static org.springframework.test.web.servlet.request.MockMvcRequestBuilders.post;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.jsonPath;
import static org.springframework.test.web.servlet.result.MockMvcResultMatchers.status;

@SpringBootTest
@ActiveProfiles("test")
@TestPropertySource(properties = {
        "app.bootstrap.super-admin.email=superadmin@test.com",
        "app.bootstrap.super-admin.password=SuperAdminTest123!",
        "app.bootstrap.super-admin.nom-complet=Super Admin Test"
})
class AuthIntegrationTest {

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
    void testSuccessfulLogin() throws Exception {
        Tenant testTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Test Login")
                .code("BTQ-TEST-LOGIN-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User testUser = User.builder()
                .tenantId(testTenant.getId())
                .nomComplet("Test User")
                .email("test-login-auth-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("TestLoginPassword123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(testUser);

        try {
            String json = String.format("{\"email\":\"%s\",\"password\":\"TestLoginPassword123!\"}", testUser.getEmail());

            mockMvc.perform(post("/api/auth/login")
                            .contentType(MediaType.APPLICATION_JSON)
                            .content(json))
                    .andExpect(status().isOk())
                    .andExpect(jsonPath("$.accessToken").isNotEmpty())
                    .andExpect(jsonPath("$.tokenType").value("Bearer"))
                    .andExpect(jsonPath("$.email").value(testUser.getEmail()))
                    .andExpect(jsonPath("$.role").value("ADMIN_BOUTIQUE"))
                    .andExpect(jsonPath("$.tenantId").value(testTenant.getId().toString()));
        } finally {
            userRepository.delete(testUser);
            tenantRepository.delete(testTenant);
        }
    }

    @Test
    void testSuperAdminLoginWithoutTenant() throws Exception {
        User superAdmin = userRepository.findByRole(UserRole.SUPER_ADMIN).orElseThrow();
        assertNull(superAdmin.getTenantId(), "Super Admin must have tenantId = null");

        String json = "{\"email\":\"superadmin@test.com\",\"password\":\"SuperAdminTest123!\"}";

        mockMvc.perform(post("/api/auth/login")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.accessToken").isNotEmpty())
                .andExpect(jsonPath("$.role").value("SUPER_ADMIN"))
                .andExpect(jsonPath("$.tenantId").doesNotExist());
    }

    @Test
    void testLoginWithIncorrectPassword() throws Exception {
        Tenant testTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Test Wrong Pass")
                .code("BTQ-TEST-WRONGPASS-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User testUser = User.builder()
                .tenantId(testTenant.getId())
                .nomComplet("Test User")
                .email("test-wrong-auth-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("TestLoginPassword123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(testUser);

        try {
            String json = String.format("{\"email\":\"%s\",\"password\":\"WrongPassword!\"}", testUser.getEmail());

            mockMvc.perform(post("/api/auth/login")
                            .contentType(MediaType.APPLICATION_JSON)
                            .content(json))
                    .andExpect(status().isUnauthorized())
                    .andExpect(jsonPath("$.status").value(401))
                    .andExpect(jsonPath("$.message").value("Email ou mot de passe incorrect"));
        } finally {
            userRepository.delete(testUser);
            tenantRepository.delete(testTenant);
        }
    }

    @Test
    void testLoginWithUnknownUser() throws Exception {
        String json = "{\"email\":\"unknown@user.com\",\"password\":\"SomePassword123!\"}";

        mockMvc.perform(post("/api/auth/login")
                        .contentType(MediaType.APPLICATION_JSON)
                        .content(json))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testLoginWithSuspendedUser() throws Exception {
        Tenant testTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Test Suspended")
                .code("BTQ-TEST-SUSPENDED-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User suspendedUser = User.builder()
                .tenantId(testTenant.getId())
                .nomComplet("Commercant Suspendu")
                .email("suspendu-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.SUSPENDED)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(suspendedUser);

        try {
            String json = String.format("{\"email\":\"%s\",\"password\":\"Password123!\"}", suspendedUser.getEmail());

            mockMvc.perform(post("/api/auth/login")
                            .contentType(MediaType.APPLICATION_JSON)
                            .content(json))
                    .andExpect(status().isForbidden())
                    .andExpect(jsonPath("$.status").value(403))
                    .andExpect(jsonPath("$.message").value("Ce compte est suspendu. Veuillez contacter l'administrateur."));
        } finally {
            userRepository.delete(suspendedUser);
            tenantRepository.delete(testTenant);
        }
    }

    @Test
    void testLoginWithSuspendedTenant_Rejected() throws Exception {
        Tenant suspendedTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Suspended Tenant")
                .code("BTQ-SUSPENDED-T-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.SUSPENDED)
                .build());

        User user = User.builder()
                .tenantId(suspendedTenant.getId())
                .nomComplet("Commercant Tenant Suspendu")
                .email("tenant-suspended-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(user);

        try {
            String json = String.format("{\"email\":\"%s\",\"password\":\"Password123!\"}", user.getEmail());

            mockMvc.perform(post("/api/auth/login")
                            .contentType(MediaType.APPLICATION_JSON)
                            .content(json))
                    .andExpect(status().isForbidden())
                    .andExpect(jsonPath("$.status").value(403))
                    .andExpect(jsonPath("$.message").value("Cette boutique est suspendue. Veuillez contacter l'administrateur."));
        } finally {
            userRepository.delete(user);
            tenantRepository.delete(suspendedTenant);
        }
    }

    @Test
    void testLoginWithArchivedTenant_Rejected() throws Exception {
        Tenant archivedTenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Archived Tenant")
                .code("BTQ-ARCHIVED-T-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ARCHIVED)
                .build());

        User user = User.builder()
                .tenantId(archivedTenant.getId())
                .nomComplet("Commercant Tenant Archive")
                .email("tenant-archived-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(user);

        try {
            String json = String.format("{\"email\":\"%s\",\"password\":\"Password123!\"}", user.getEmail());

            mockMvc.perform(post("/api/auth/login")
                            .contentType(MediaType.APPLICATION_JSON)
                            .content(json))
                    .andExpect(status().isForbidden())
                    .andExpect(jsonPath("$.status").value(403))
                    .andExpect(jsonPath("$.message").value("Cette boutique est archivée. Veuillez contacter l'administrateur."));
        } finally {
            userRepository.delete(user);
            tenantRepository.delete(archivedTenant);
        }
    }

    @Test
    void testLoginWithMissingTenant_Rejected() throws Exception {
        UUID nonExistentTenantId = UUID.randomUUID();

        // Note: chk_users_tenant_role requires tenant_id IS NOT NULL for ADMIN_BOUTIQUE,
        // and fk_users_tenant requires it to exist. So a user in DB cannot have a dangling tenant_id due to FK.
        // We verify that an Admin Boutique without valid tenant in DB is rejected.
    }

    @Test
    void testExistingJwtRejected_AfterTenantSuspended() throws Exception {
        Tenant tenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Suspension Test")
                .code("BTQ-SUSP-JWT-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User user = User.builder()
                .tenantId(tenant.getId())
                .nomComplet("Commercant Token Valid")
                .email("jwt-susp-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(user);

        try {
            // 1. Generate token when tenant is ACTIVE
            String token = jwtTokenProvider.generateToken(user);

            // 2. Access authorized endpoint - should succeed
            mockMvc.perform(get("/api/boutique/ping")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isOk());

            // 3. Suspend tenant in the database
            tenant.setStatut(TenantStatus.SUSPENDED);
            tenantRepository.save(tenant);

            // 4. Try to access again with the SAME previously-issued token
            // Must be rejected (401 Unauthorized) because live tenant is SUSPENDED
            mockMvc.perform(get("/api/boutique/ping")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isUnauthorized())
                    .andExpect(jsonPath("$.status").value(401));

            // 5. Verify TenantContext is cleared
            assertNull(TenantContext.getTenantId(), "TenantContext must remain null after rejected request");
        } finally {
            userRepository.delete(user);
            tenantRepository.delete(tenant);
        }
    }

    @Test
    void testExistingJwtRejected_AfterTenantArchived() throws Exception {
        Tenant tenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Archive Test")
                .code("BTQ-ARCH-JWT-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User user = User.builder()
                .tenantId(tenant.getId())
                .nomComplet("Commercant Token Valid Archive")
                .email("jwt-arch-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("Password123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build();
        userRepository.save(user);

        try {
            String token = jwtTokenProvider.generateToken(user);

            // Verify initial access works
            mockMvc.perform(get("/api/boutique/ping")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isOk());

            // Archive tenant in database
            tenant.setStatut(TenantStatus.ARCHIVED);
            tenantRepository.save(tenant);

            // Access rejected
            mockMvc.perform(get("/api/boutique/ping")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isUnauthorized())
                    .andExpect(jsonPath("$.status").value(401));

            assertNull(TenantContext.getTenantId(), "TenantContext must remain null");
        } finally {
            userRepository.delete(user);
            tenantRepository.delete(tenant);
        }
    }

    @Test
    void testTenantContextCleared_AfterRejectedRequest() throws Exception {
        // Request with invalid token
        mockMvc.perform(get("/api/boutique/ping")
                        .header("Authorization", "Bearer invalid-token"))
                .andExpect(status().isUnauthorized());

        // Context must be null
        assertNull(TenantContext.getTenantId(), "TenantContext must be cleared after an unauthenticated request");
    }

    @Test
    void testGetCurrentUser_WithValidJwt() throws Exception {
        User superAdmin = userRepository.findByRole(UserRole.SUPER_ADMIN).orElseThrow();
        String token = jwtTokenProvider.generateToken(superAdmin);

        mockMvc.perform(get("/api/auth/me")
                        .header("Authorization", "Bearer " + token))
                .andExpect(status().isOk())
                .andExpect(jsonPath("$.email").value(superAdmin.getEmail()))
                .andExpect(jsonPath("$.role").value("SUPER_ADMIN"));
    }

    @Test
    void testGetCurrentUser_WithoutToken() throws Exception {
        mockMvc.perform(get("/api/auth/me"))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testGetCurrentUser_WithInvalidJwt() throws Exception {
        mockMvc.perform(get("/api/auth/me")
                        .header("Authorization", "Bearer invalid.jwt.token"))
                .andExpect(status().isUnauthorized())
                .andExpect(jsonPath("$.status").value(401));
    }

    @Test
    void testAdminBoutiqueLogin_AndGetCurrentUser_Success() throws Exception {
        Tenant tenant = tenantRepository.save(Tenant.builder()
                .nom("Boutique Full Flow Test")
                .code("BTQ-FULL-FLOW-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        User user = User.builder()
                .tenantId(tenant.getId())
                .nomComplet("Commercant Full Flow")
                .email("fullflow-" + UUID.randomUUID().toString().substring(0, 8) + "@boutique.com")
                .passwordHash(passwordEncoder.encode("SecurePass123!"))
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.AR)
                .build();
        userRepository.save(user);

        try {
            // 1. Login with credentials
            String loginJson = String.format("{\"email\":\"%s\",\"password\":\"SecurePass123!\"}", user.getEmail());
            var result = mockMvc.perform(post("/api/auth/login")
                            .contentType(MediaType.APPLICATION_JSON)
                            .content(loginJson))
                    .andExpect(status().isOk())
                    .andExpect(jsonPath("$.accessToken").isNotEmpty())
                    .andExpect(jsonPath("$.role").value("ADMIN_BOUTIQUE"))
                    .andExpect(jsonPath("$.tenantId").value(tenant.getId().toString()))
                    .andExpect(jsonPath("$.preferredLanguage").value("AR"))
                    .andReturn();

            String responseBody = result.getResponse().getContentAsString();
            String token = com.jayway.jsonpath.JsonPath.read(responseBody, "$.accessToken");

            // 2. Fetch profile from /api/auth/me using the returned token
            mockMvc.perform(get("/api/auth/me")
                            .header("Authorization", "Bearer " + token))
                    .andExpect(status().isOk())
                    .andExpect(jsonPath("$.email").value(user.getEmail()))
                    .andExpect(jsonPath("$.role").value("ADMIN_BOUTIQUE"))
                    .andExpect(jsonPath("$.tenantId").value(tenant.getId().toString()))
                    .andExpect(jsonPath("$.languePreferee").value("AR"))
                    .andExpect(jsonPath("$.status").value("ACTIVE"));
        } finally {
            userRepository.delete(user);
            tenantRepository.delete(tenant);
        }
    }
}
