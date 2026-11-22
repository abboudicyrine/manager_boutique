package com.boutiquemanager.test;

import org.junit.jupiter.api.Test;

import static org.junit.jupiter.api.Assertions.*;

class TestDatabaseSafetyGuardTest {

    @Test
    void testValidateUrl_DevDatabase_ThrowsException() {
        String devUrl = "jdbc:postgresql://localhost:5432/boutique_manager_db";
        IllegalStateException ex = assertThrows(IllegalStateException.class, () ->
                TestDatabaseSafetyGuard.validateUrl(devUrl));
        assertTrue(ex.getMessage().contains("CRITICAL SAFETY VIOLATION"));
        assertTrue(ex.getMessage().contains("boutique_manager_test_db"));
    }

    @Test
    void testValidateUrl_DevDatabaseWithParams_ThrowsException() {
        String devUrlWithParams = "jdbc:postgresql://localhost:5432/boutique_manager_db?sslmode=disable";
        IllegalStateException ex = assertThrows(IllegalStateException.class, () ->
                TestDatabaseSafetyGuard.validateUrl(devUrlWithParams));
        assertTrue(ex.getMessage().contains("CRITICAL SAFETY VIOLATION"));
    }

    @Test
    void testValidateUrl_TestDatabase_Allowed() {
        String testUrl = "jdbc:postgresql://localhost:5432/boutique_manager_test_db";
        assertDoesNotThrow(() -> TestDatabaseSafetyGuard.validateUrl(testUrl));
    }

    @Test
    void testValidateUrl_NullOrEmpty_Allowed() {
        assertDoesNotThrow(() -> TestDatabaseSafetyGuard.validateUrl(null));
        assertDoesNotThrow(() -> TestDatabaseSafetyGuard.validateUrl(""));
        assertDoesNotThrow(() -> TestDatabaseSafetyGuard.validateUrl("   "));
    }
}
