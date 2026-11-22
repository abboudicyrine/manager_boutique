package com.boutiquemanager.common.audit;

import com.boutiquemanager.common.audit.entity.AuditLog;
import com.boutiquemanager.common.audit.repository.AuditLogRepository;
import com.boutiquemanager.tenant.entity.Tenant;
import com.boutiquemanager.tenant.entity.TenantStatus;
import com.boutiquemanager.tenant.repository.TenantRepository;
import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.context.ActiveProfiles;
import org.springframework.transaction.annotation.Transactional;

import java.util.Optional;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;

@SpringBootTest
@ActiveProfiles("test")
public class AuditLogPersistenceTest {

    @Autowired
    private AuditLogRepository auditLogRepository;

    @Autowired
    private UserRepository userRepository;

    @Autowired
    private TenantRepository tenantRepository;

    private User actor;
    private Tenant tenant;

    @BeforeEach
    void setUp() {
        tenant = tenantRepository.save(Tenant.builder()
                .nom("Audit Test Boutique")
                .code("BTQ-AUDIT-" + UUID.randomUUID().toString().substring(0, 8))
                .statut(TenantStatus.ACTIVE)
                .build());

        actor = userRepository.save(User.builder()
                .tenantId(tenant.getId())
                .nomComplet("Audit Actor")
                .email("audit-actor-" + UUID.randomUUID().toString().substring(0, 8) + "@test.com")
                .passwordHash("hash")
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .build());
    }

    @AfterEach
    void tearDown() {
        auditLogRepository.deleteAll();
        if (actor != null && actor.getId() != null) userRepository.deleteById(actor.getId());
        if (tenant != null && tenant.getId() != null) tenantRepository.deleteById(tenant.getId());
    }

    @Test
    void testAuditLog_InsertAndRetrieve_ValidJson() {
        String beforeJson = "{\"status\":\"BROUILLON\",\"montant\":100.500}";
        String afterJson = "{\"status\":\"VALIDEE\",\"montant\":100.500,\"validatedBy\":\"" + actor.getId() + "\"}";

        AuditLog log = AuditLog.builder()
                .tenantId(tenant.getId())
                .actorUserId(actor.getId())
                .entityType("INVOICE")
                .entityId(UUID.randomUUID())
                .action("VALIDATE")
                .beforeJson(beforeJson)
                .afterJson(afterJson)
                .build();

        AuditLog saved = auditLogRepository.save(log);
        assertNotNull(saved.getId(), "AuditLog ID must be generated");
        assertNotNull(saved.getCreatedAt(), "CreatedAt must be set by @PrePersist");

        Optional<AuditLog> retrievedOpt = auditLogRepository.findById(saved.getId());
        assertTrue(retrievedOpt.isPresent(), "AuditLog should be retrieved from test database");

        AuditLog retrieved = retrievedOpt.get();
        assertEquals("INVOICE", retrieved.getEntityType());
        assertEquals("VALIDATE", retrieved.getAction());
        assertEquals(tenant.getId(), retrieved.getTenantId());
        assertEquals(actor.getId(), retrieved.getActorUserId());

        // Verify JSON string contents match
        assertNotNull(retrieved.getBeforeJson());
        assertNotNull(retrieved.getAfterJson());
        assertTrue(retrieved.getBeforeJson().contains("status"));
        assertTrue(retrieved.getBeforeJson().contains("BROUILLON"));
        assertTrue(retrieved.getAfterJson().contains("status"));
        assertTrue(retrieved.getAfterJson().contains("VALIDEE"));
        assertTrue(retrieved.getAfterJson().contains(actor.getId().toString()));
    }

    @Test
    void testAuditLog_InsertAndRetrieve_NullableJson() {
        AuditLog log = AuditLog.builder()
                .tenantId(tenant.getId())
                .actorUserId(actor.getId())
                .entityType("INVOICE")
                .entityId(UUID.randomUUID())
                .action("CREATE")
                .beforeJson(null)
                .afterJson(null)
                .build();

        AuditLog saved = auditLogRepository.save(log);
        assertNotNull(saved.getId());

        Optional<AuditLog> retrievedOpt = auditLogRepository.findById(saved.getId());
        assertTrue(retrievedOpt.isPresent());

        AuditLog retrieved = retrievedOpt.get();
        assertNull(retrieved.getBeforeJson(), "beforeJson should be null");
        assertNull(retrieved.getAfterJson(), "afterJson should be null");
    }

    @Test
    void testAuditLog_PlatformLevelEvent_WithoutTenant() {
        // Platform events (SuperAdmin action) have tenant_id = null
        AuditLog log = AuditLog.builder()
                .tenantId(null)
                .actorUserId(actor.getId())
                .entityType("TENANT")
                .entityId(tenant.getId())
                .action("SUSPEND")
                .beforeJson("{\"statut\":\"ACTIVE\"}")
                .afterJson("{\"statut\":\"SUSPENDED\"}")
                .build();

        AuditLog saved = auditLogRepository.save(log);
        assertNotNull(saved.getId());
        assertNull(saved.getTenantId(), "Platform audit log should have tenantId = null");

        Optional<AuditLog> retrieved = auditLogRepository.findById(saved.getId());
        assertTrue(retrieved.isPresent());
        assertNull(retrieved.get().getTenantId());
    }
}
