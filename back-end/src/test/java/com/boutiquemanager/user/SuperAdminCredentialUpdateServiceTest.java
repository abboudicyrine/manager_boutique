package com.boutiquemanager.user;

import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import com.boutiquemanager.user.repository.UserRepository;
import com.boutiquemanager.user.service.SuperAdminCredentialUpdateService;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.junit.jupiter.api.extension.ExtendWith;
import org.mockito.Mock;
import org.mockito.junit.jupiter.MockitoExtension;
import org.springframework.security.crypto.password.PasswordEncoder;

import java.util.Optional;
import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;
import static org.mockito.ArgumentMatchers.anyString;
import static org.mockito.Mockito.*;

@ExtendWith(MockitoExtension.class)
class SuperAdminCredentialUpdateServiceTest {

    @Mock
    private UserRepository userRepository;

    @Mock
    private PasswordEncoder passwordEncoder;

    private SuperAdminCredentialUpdateService updateService;

    @BeforeEach
    void setUp() {
        updateService = new SuperAdminCredentialUpdateService(userRepository, passwordEncoder);
    }

    @Test
    void testDefaultTargetEmailIsPreconfigured() {
        assertEquals("cyrineaboudi6@gmail.com", updateService.getNewEmail());
    }

    @Test
    void testUpdate_ThrowsWhenPasswordMissing() {
        updateService.setNewPassword("");

        IllegalStateException ex = assertThrows(IllegalStateException.class, () -> updateService.run());
        assertTrue(ex.getMessage().contains("app.recovery.super-admin.password"));
    }

    @Test
    void testUpdate_ThrowsWhenNoSuperAdminExists() {
        updateService.setNewPassword("SecurePass123!");

        when(userRepository.findByRole(UserRole.SUPER_ADMIN)).thenReturn(Optional.empty());

        IllegalStateException ex = assertThrows(IllegalStateException.class, () -> updateService.run());
        assertTrue(ex.getMessage().contains("No SUPER_ADMIN account found"));
    }

    @Test
    void testUpdate_ThrowsWhenEmailTakenByAnotherUser() {
        updateService.setNewPassword("SecurePass123!");

        UUID adminId = UUID.randomUUID();
        User superAdmin = User.builder()
                .id(adminId)
                .email("otheradmin@boutique.tn")
                .role(UserRole.SUPER_ADMIN)
                .status(UserStatus.ACTIVE)
                .build();

        UUID otherUserId = UUID.randomUUID();
        User otherUser = User.builder()
                .id(otherUserId)
                .email("cyrineaboudi6@gmail.com")
                .role(UserRole.ADMIN_BOUTIQUE)
                .build();

        when(userRepository.findByRole(UserRole.SUPER_ADMIN)).thenReturn(Optional.of(superAdmin));
        when(userRepository.findByEmail("cyrineaboudi6@gmail.com")).thenReturn(Optional.of(otherUser));

        IllegalStateException ex = assertThrows(IllegalStateException.class, () -> updateService.run());
        assertTrue(ex.getMessage().contains("already assigned to another user"));
    }

    @Test
    void testUpdate_Success_PreservesUuidAndRoleAndHashesPassword() {
        UUID originalUuid = UUID.randomUUID();
        User existingAdmin = User.builder()
                .id(originalUuid)
                .nomComplet("Super Administrateur")
                .email("oldadmin@boutique.tn")
                .passwordHash("oldHash")
                .role(UserRole.SUPER_ADMIN)
                .status(UserStatus.ACTIVE)
                .build();

        updateService.setNewPassword("NewSecurePass123!");

        when(userRepository.findByRole(UserRole.SUPER_ADMIN)).thenReturn(Optional.of(existingAdmin));
        when(userRepository.findByEmail("cyrineaboudi6@gmail.com")).thenReturn(Optional.empty());
        when(passwordEncoder.encode(anyString())).thenReturn("newBcryptHashedPassword");

        assertDoesNotThrow(() -> updateService.run());

        assertEquals(originalUuid, existingAdmin.getId(), "UUID must strictly be preserved");
        assertEquals("cyrineaboudi6@gmail.com", existingAdmin.getEmail());
        assertEquals("newBcryptHashedPassword", existingAdmin.getPasswordHash());
        assertEquals(UserRole.SUPER_ADMIN, existingAdmin.getRole());
        assertEquals(UserStatus.ACTIVE, existingAdmin.getStatus());

        verify(userRepository, times(1)).save(existingAdmin);
    }
}
