package com.boutiquemanager.security;

import org.junit.jupiter.api.AfterEach;
import org.junit.jupiter.api.Test;

import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;

class TenantContextTest {

    @AfterEach
    void tearDown() {
        TenantContext.clear();
    }

    @Test
    void testTenantContext_SetAndGet() {
        UUID tenantId = UUID.randomUUID();
        TenantContext.setTenantId(tenantId);

        assertEquals(tenantId, TenantContext.getTenantId());
        assertEquals(tenantId, TenantContext.getRequiredTenantId());
    }

    @Test
    void testTenantContext_GetRequiredTenantId_ThrowsWhenMissing() {
        TenantContext.clear();
        assertNull(TenantContext.getTenantId());

        IllegalStateException ex = assertThrows(IllegalStateException.class, TenantContext::getRequiredTenantId);
        assertTrue(ex.getMessage().contains("Contexte boutique"));
    }

    @Test
    void testTenantContext_Clear() {
        UUID tenantId = UUID.randomUUID();
        TenantContext.setTenantId(tenantId);
        TenantContext.clear();

        assertNull(TenantContext.getTenantId());
    }
}
