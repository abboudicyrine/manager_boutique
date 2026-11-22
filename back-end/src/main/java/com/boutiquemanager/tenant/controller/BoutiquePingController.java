package com.boutiquemanager.tenant.controller;

import com.boutiquemanager.security.TenantContext;
import org.springframework.http.ResponseEntity;
import org.springframework.security.access.prepost.PreAuthorize;
import org.springframework.web.bind.annotation.GetMapping;
import org.springframework.web.bind.annotation.RequestMapping;
import org.springframework.web.bind.annotation.RestController;

import java.util.Map;
import java.util.UUID;

/**
 * Dedicated business ping controller for Boutique Admin.
 * Verifies role authorization and thread-local TenantContext presence.
 */
@RestController
@RequestMapping("/api/boutique")
@PreAuthorize("hasRole('ADMIN_BOUTIQUE')")
public class BoutiquePingController {

    @GetMapping("/ping")
    public ResponseEntity<Map<String, Object>> ping() {
        UUID tenantId = TenantContext.getRequiredTenantId();
        return ResponseEntity.ok(Map.of(
                "status", "OK",
                "role", "ADMIN_BOUTIQUE",
                "tenantId", tenantId.toString()
        ));
    }
}
