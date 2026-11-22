package com.boutiquemanager;

import org.flywaydb.core.Flyway;
import org.flywaydb.core.api.MigrationInfo;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.context.ActiveProfiles;

import static org.junit.jupiter.api.Assertions.*;

@SpringBootTest
@ActiveProfiles("test")
public class FlywayMigrationTest {

    @Autowired
    private Flyway flyway;

    @Test
    void executeFlywayMigration() {
        MigrationInfo current = flyway.info().current();
        assertNotNull(current, "Flyway migration should have applied on test database");
        assertEquals("1", current.getVersion().getVersion(), "Flyway migration V1 must be the current version");
        assertTrue(current.getState().isApplied(), "Flyway migration V1 must be applied");
        assertDoesNotThrow(() -> flyway.validate(), "Flyway validation should pass with no schema drift on test database");
    }
}
