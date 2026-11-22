package com.boutiquemanager.auth.dto;

import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import lombok.AllArgsConstructor;
import lombok.Builder;
import lombok.Data;
import lombok.NoArgsConstructor;

import java.util.UUID;

@Data
@Builder
@NoArgsConstructor
@AllArgsConstructor
public class UserMeResponse {

    private UUID id;
    private UUID tenantId;
    private String nomComplet;
    private String email;
    private String telephone;
    private UserRole role;
    private UserStatus status;
    private PreferredLanguage languePreferee;
}
