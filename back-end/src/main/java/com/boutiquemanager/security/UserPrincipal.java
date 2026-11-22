package com.boutiquemanager.security;

import com.boutiquemanager.tenant.entity.TenantStatus;
import com.boutiquemanager.user.entity.PreferredLanguage;
import com.boutiquemanager.user.entity.User;
import com.boutiquemanager.user.entity.UserRole;
import com.boutiquemanager.user.entity.UserStatus;
import lombok.Getter;
import org.springframework.security.core.GrantedAuthority;
import org.springframework.security.core.authority.SimpleGrantedAuthority;
import org.springframework.security.core.userdetails.UserDetails;

import java.util.Collection;
import java.util.List;
import java.util.UUID;

@Getter
public class UserPrincipal implements UserDetails {

    private final UUID id;
    private final UUID tenantId;
    private final TenantStatus tenantStatus;
    private final String email;
    private final String passwordHash;
    private final String nomComplet;
    private final UserRole role;
    private final UserStatus status;
    private final PreferredLanguage languePreferee;
    private final Collection<? extends GrantedAuthority> authorities;

    public UserPrincipal(User user) {
        this(user, null);
    }

    public UserPrincipal(User user, TenantStatus tenantStatus) {
        this.id = user.getId();
        this.tenantId = user.getTenantId();
        this.tenantStatus = tenantStatus;
        this.email = user.getEmail();
        this.passwordHash = user.getPasswordHash();
        this.nomComplet = user.getNomComplet();
        this.role = user.getRole();
        this.status = user.getStatus();
        this.languePreferee = user.getLanguePreferee();
        this.authorities = List.of(new SimpleGrantedAuthority("ROLE_" + user.getRole().name()));
    }

    @Override
    public Collection<? extends GrantedAuthority> getAuthorities() {
        return authorities;
    }

    @Override
    public String getPassword() {
        return passwordHash;
    }

    @Override
    public String getUsername() {
        return email;
    }

    @Override
    public boolean isAccountNonExpired() {
        return true;
    }

    @Override
    public boolean isAccountNonLocked() {
        return status == UserStatus.ACTIVE;
    }

    @Override
    public boolean isCredentialsNonExpired() {
        return true;
    }

    @Override
    public boolean isEnabled() {
        return status == UserStatus.ACTIVE;
    }
}
