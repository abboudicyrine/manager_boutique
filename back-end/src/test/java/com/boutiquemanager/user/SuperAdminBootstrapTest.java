package com.boutiquemanager.user;

import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.repository.UserRepository;
import com.boutiquemanager.user.service.SuperAdminBootstrapService;
import org.junit.jupiter.api.Test;
import org.springframework.beans.factory.annotation.Autowired;
import org.springframework.boot.test.context.SpringBootTest;
import org.springframework.test.context.ActiveProfiles;

import java.util.Optional;

import static org.junit.jupiter.api.Assertions.*;

@SpringBootTest
@ActiveProfiles("test")
class SuperAdminBootstrapTest {

    @Autowired
    private UserRepository userRepository;

    @Autowired
    private SuperAdminBootstrapService bootstrapService;

    @Test
    void testSuperAdminBootstrap_CreatedAndIdempotent() {
        // Super Admin must exist after bootstrap
        Optional<User> superAdminOptional = userRepository.findByRole(UserRole.SUPER_ADMIN);
        assertTrue(superAdminOptional.isPresent(), "Super Admin account should have been created by the bootstrap service");

        User existingAdmin = superAdminOptional.get();
        assertEquals(UserRole.SUPER_ADMIN, existingAdmin.getRole());
        assertNotNull(existingAdmin.getPasswordHash());

        // Run bootstrap again to test idempotency
        assertDoesNotThrow(() -> bootstrapService.run(null));

        // Verify still exactly one super admin
        long count = userRepository.findAll().stream()
                .filter(u -> u.getRole() == UserRole.SUPER_ADMIN)
                .count();
        assertEquals(1, count, "There must strictly remain exactly ONE Super Admin in the system");
    }
}
