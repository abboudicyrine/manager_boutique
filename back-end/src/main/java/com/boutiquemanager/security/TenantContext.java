package com.boutiquemanager.security;

import java.util.UUID;

/**
 * Thread-local tenant context holder for Spring Boot.
 * Provides fail-closed behavior when tenant context is missing.
 * Cleared in finally blocks of security filters to prevent thread pool leaks.
 */
public final class TenantContext {

    private static final ThreadLocal<UUID> CURRENT_TENANT = new ThreadLocal<>();

    private TenantContext() {}

    public static void setTenantId(UUID tenantId) {
        CURRENT_TENANT.set(tenantId);
    }

    public static UUID getTenantId() {
        return CURRENT_TENANT.get();
    }

    public static UUID getRequiredTenantId() {
        UUID tenantId = CURRENT_TENANT.get();
        if (tenantId == null) {
            throw new IllegalStateException("Accès refusé - Contexte boutique (tenant) non défini.");
        }
        return tenantId;
    }

    public static void clear() {
        CURRENT_TENANT.remove();
    }
}
