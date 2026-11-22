package com.boutiquemanager.security;

import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import org.junit.jupiter.api.BeforeEach;
import org.junit.jupiter.api.Test;
import org.springframework.test.util.ReflectionTestUtils;

import java.util.UUID;

import static org.junit.jupiter.api.Assertions.*;

class JwtTokenProviderTest {

    private JwtTokenProvider jwtTokenProvider;
    private User testSuperAdmin;
    private User testBoutiqueAdmin;
    private UUID testTenantId;

    @BeforeEach
    void setUp() {
        jwtTokenProvider = new JwtTokenProvider();
        ReflectionTestUtils.setField(jwtTokenProvider, "jwtSecret", "c3VwZXJfc2VjcmV0X2tleV9mb3JfYm91dGlxdWVfbWFuYWdlcl92MV9zZWN1cmVfMjU2X2JpdHM=");
        ReflectionTestUtils.setField(jwtTokenProvider, "jwtExpirationMs", 3600000L); // 1 hour
        jwtTokenProvider.init();

        testSuperAdmin = User.builder()
                .id(UUID.randomUUID())
                .nomComplet("Super Administrateur")
                .email("admin@boutiquemanager.com")
                .role(UserRole.SUPER_ADMIN)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.FR)
                .passwordHash("hashed")
                .build();

        testTenantId = UUID.randomUUID();
        testBoutiqueAdmin = User.builder()
                .id(UUID.randomUUID())
                .tenantId(testTenantId)
                .nomComplet("Commercant Test")
                .email("commercant@boutique.tn")
                .role(UserRole.ADMIN_BOUTIQUE)
                .status(UserStatus.ACTIVE)
                .languePreferee(PreferredLanguage.AR)
                .passwordHash("hashed")
                .build();
    }

    @Test
    void testSuperAdminToken_NoTenantId() {
        String token = jwtTokenProvider.generateToken(testSuperAdmin);
        assertNotNull(token);
        assertTrue(jwtTokenProvider.validateToken(token));

        assertEquals(testSuperAdmin.getId(), jwtTokenProvider.getUserIdFromToken(token));
        assertEquals(testSuperAdmin.getEmail(), jwtTokenProvider.getEmailFromToken(token));
        assertEquals(UserRole.SUPER_ADMIN, jwtTokenProvider.getRoleFromToken(token));
        assertNull(jwtTokenProvider.getTenantIdFromToken(token), "SUPER_ADMIN must not have a tenantId claim");
    }

    @Test
    void testBoutiqueAdminToken_IncludesTenantId() {
        String token = jwtTokenProvider.generateToken(testBoutiqueAdmin);
        assertNotNull(token);
        assertTrue(jwtTokenProvider.validateToken(token));

        assertEquals(testBoutiqueAdmin.getId(), jwtTokenProvider.getUserIdFromToken(token));
        assertEquals(testBoutiqueAdmin.getEmail(), jwtTokenProvider.getEmailFromToken(token));
        assertEquals(UserRole.ADMIN_BOUTIQUE, jwtTokenProvider.getRoleFromToken(token));
        assertEquals(testTenantId, jwtTokenProvider.getTenantIdFromToken(token), "ADMIN_BOUTIQUE must have tenantId claim");
        assertEquals(PreferredLanguage.AR, jwtTokenProvider.getPreferredLanguageFromToken(token));
    }

    @Test
    void testValidateToken_InvalidSignature() {
        String token = jwtTokenProvider.generateToken(testSuperAdmin);
        String tamperedToken = token.substring(0, token.length() - 5) + "abcde";
        assertFalse(jwtTokenProvider.validateToken(tamperedToken));
    }

    @Test
    void testValidateToken_MalformedToken() {
        assertFalse(jwtTokenProvider.validateToken("not.a.valid.jwt.token"));
        assertFalse(jwtTokenProvider.validateToken(""));
        assertFalse(jwtTokenProvider.validateToken(null));
    }

    @Test
    void testValidateToken_ExpiredToken() {
        JwtTokenProvider shortLivedProvider = new JwtTokenProvider();
        ReflectionTestUtils.setField(shortLivedProvider, "jwtSecret", "c3VwZXJfc2VjcmV0X2tleV9mb3JfYm91dGlxdWVfbWFuYWdlcl92MV9zZWN1cmVfMjU2X2JpdHM=");
        ReflectionTestUtils.setField(shortLivedProvider, "jwtExpirationMs", -1000L); // Already expired in the past
        shortLivedProvider.init();

        String expiredToken = shortLivedProvider.generateToken(testSuperAdmin);
        assertFalse(jwtTokenProvider.validateToken(expiredToken));
    }
}
