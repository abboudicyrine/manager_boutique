package com.boutiquemanager.auth.dto;

import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.UserRole;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;

import java.util.UUID;

@Data
@Builder
@NoArgsConstructor
@AllArgsConstructor
public class LoginResponse {

    private String accessToken;
    @Builder.Default
    private String tokenType = "Bearer";
    private long expiresIn;
    private UUID userId;
    private UUID tenantId;
    private String email;
    private UserRole role;
    private PreferredLanguage preferredLanguage;
}
